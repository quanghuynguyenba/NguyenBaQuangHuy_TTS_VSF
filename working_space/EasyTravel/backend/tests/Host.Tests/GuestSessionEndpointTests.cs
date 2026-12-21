using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Users;
using Users.Infrastructure.Persistence;
using Xunit;

namespace Host.Tests;

public sealed class GuestSessionEndpointTests(EasyTravelApiFactory factory)
    : IClassFixture<EasyTravelApiFactory>, IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await UsersModule.ApplyMigrationsAsync(factory.Services);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Post_without_cookie_returns_201_sets_httponly_cookie_and_hides_token()
    {
        using var client = CreateNoCookieClient(factory);
        using var response = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/users/me", response.Headers.Location?.ToString());

        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("et_guest=", setCookie, StringComparison.Ordinal);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("max-age=2592000", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secure", setCookie, StringComparison.OrdinalIgnoreCase);

        var token = ExtractCookieValue(setCookie);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(token, body, StringComparison.Ordinal);

        using var doc = JsonDocument.Parse(body);
        Assert.True(Guid.TryParse(doc.RootElement.GetProperty("guestId").GetString(), out _));
        Assert.True(doc.RootElement.TryGetProperty("expiresAt", out _));
    }

    [Fact]
    public async Task Stored_row_contains_only_hash_of_cookie_token()
    {
        using var client = CreateNoCookieClient(factory);
        using var response = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var token = ExtractCookieValue(Assert.Single(response.Headers.GetValues("Set-Cookie")));
        Assert.True(Users.Domain.GuestToken.TryHash(token, out var expectedHash));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        var row = await db.GuestSessions.SingleOrDefaultAsync(x => x.TokenHash == expectedHash);

        Assert.NotNull(row);
        Assert.Equal(SHA256.HashData(System.Buffers.Text.Base64Url.DecodeFromChars(token)), row.TokenHash);
        Assert.Equal(32, row.TokenHash.Length);

        var columns = await db.Database
            .SqlQueryRaw<string>(
                """
                SELECT column_name AS "Value"
                FROM information_schema.columns
                WHERE table_schema = 'users' AND table_name = 'guest_sessions'
                ORDER BY column_name
                """)
            .ToListAsync();
        Assert.Equal(["created_at", "expires_at", "id", "token_hash"], columns);
    }

    [Fact]
    public async Task Post_with_valid_cookie_returns_200_same_guest_without_new_row()
    {
        using var client = CreateNoCookieClient(factory);
        using var first = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        var cookie = Assert.Single(first.Headers.GetValues("Set-Cookie"));
        var token = ExtractCookieValue(cookie);
        using var firstDoc = JsonDocument.Parse(await first.Content.ReadAsStringAsync());
        var firstGuestId = firstDoc.RootElement.GetProperty("guestId").GetString();

        var countBefore = await CountSessionsAsync(factory.Services);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users/guest-sessions");
        request.Headers.Add("Cookie", $"et_guest={token}");
        using var second = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.False(second.Headers.Contains("Set-Cookie"));
        using var secondDoc = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        Assert.Equal(firstGuestId, secondDoc.RootElement.GetProperty("guestId").GetString());
        Assert.Equal(countBefore, await CountSessionsAsync(factory.Services));
    }

    [Fact]
    public async Task Post_with_expired_or_malformed_cookie_creates_new_session()
    {
        using var client = CreateNoCookieClient(factory);

        using var malformedRequest = new HttpRequestMessage(HttpMethod.Post, "/api/users/guest-sessions");
        malformedRequest.Headers.Add("Cookie", "et_guest=bad-token");
        using var malformedResp = await client.SendAsync(malformedRequest);
        Assert.Equal(HttpStatusCode.Created, malformedResp.StatusCode);

        using var unknownRequest = new HttpRequestMessage(HttpMethod.Post, "/api/users/guest-sessions");
        unknownRequest.Headers.Add("Cookie", $"et_guest={Users.Domain.GuestToken.New().Value}");
        using var unknownResp = await client.SendAsync(unknownRequest);
        Assert.Equal(HttpStatusCode.Created, unknownResp.StatusCode);
    }

    [Fact]
    public async Task Post_with_expired_cookie_creates_new_session_and_overwrites_cookie()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 12, 21, 7, 0, 0, TimeSpan.Zero));
        using var timeFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Users:GuestSession:CreatePermitPerMinute", "1000");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(fakeTime);
            });
        });

        using var client = CreateNoCookieClient(timeFactory);
        using var first = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        var oldToken = ExtractCookieValue(Assert.Single(first.Headers.GetValues("Set-Cookie")));
        using var firstDoc = JsonDocument.Parse(await first.Content.ReadAsStringAsync());
        var firstGuestId = firstDoc.RootElement.GetProperty("guestId").GetString();

        fakeTime.Advance(TimeSpan.FromDays(31));

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users/guest-sessions");
        request.Headers.Add("Cookie", $"et_guest={oldToken}");
        using var second = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var newToken = ExtractCookieValue(Assert.Single(second.Headers.GetValues("Set-Cookie")));
        Assert.NotEqual(oldToken, newToken);
        using var secondDoc = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        Assert.NotEqual(firstGuestId, secondDoc.RootElement.GetProperty("guestId").GetString());
    }

    [Fact]
    public async Task Get_me_with_cookie_returns_guest()
    {
        using var client = CreateNoCookieClient(factory);
        using var createResp = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        var token = ExtractCookieValue(Assert.Single(createResp.Headers.GetValues("Set-Cookie")));
        using var createDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
        var guestId = createDoc.RootElement.GetProperty("guestId").GetString();

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        meRequest.Headers.Add("Cookie", $"et_guest={token}");
        using var meResp = await client.SendAsync(meRequest);

        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);
        using var meDoc = JsonDocument.Parse(await meResp.Content.ReadAsStringAsync());
        Assert.Equal("guest", meDoc.RootElement.GetProperty("kind").GetString());
        Assert.Equal(guestId, meDoc.RootElement.GetProperty("guestId").GetString());
        Assert.True(meDoc.RootElement.TryGetProperty("expiresAt", out _));
    }

    [Fact]
    public async Task Get_me_without_or_with_invalid_cookie_returns_401_problem_details()
    {
        using var client = CreateNoCookieClient(factory);

        using var noCookieResp = await client.GetAsync(new Uri("/api/users/me", UriKind.Relative));
        await AssertGuestSessionRequiredAsync(noCookieResp);

        using var badRequest = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        badRequest.Headers.Add("Cookie", "et_guest=invalid");
        using var badResp = await client.SendAsync(badRequest);
        await AssertGuestSessionRequiredAsync(badResp);
    }

    [Fact]
    public async Task Get_me_with_expired_cookie_returns_401_problem_details()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 12, 21, 7, 0, 0, TimeSpan.Zero));
        using var timeFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Users:GuestSession:CreatePermitPerMinute", "1000");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(fakeTime);
            });
        });

        using var client = CreateNoCookieClient(timeFactory);
        using var createResp = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        var token = ExtractCookieValue(Assert.Single(createResp.Headers.GetValues("Set-Cookie")));

        fakeTime.Advance(TimeSpan.FromDays(31));

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        meRequest.Headers.Add("Cookie", $"et_guest={token}");
        using var meResp = await client.SendAsync(meRequest);

        await AssertGuestSessionRequiredAsync(meResp);
    }

    [Fact]
    public async Task Protected_unknown_route_without_session_returns_401()
    {
        using var client = CreateNoCookieClient(factory);
        using var response = await client.GetAsync(new Uri("/api/users/missing", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Health_is_reachable_without_session()
    {
        factory.AgentHandler.Responder = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        using var client = CreateNoCookieClient(factory);
        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Session_is_renewed_and_cookie_reissued_after_half_lifetime()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 12, 21, 7, 0, 0, TimeSpan.Zero));
        using var timeFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Users:GuestSession:CreatePermitPerMinute", "1000");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(fakeTime);
            });
        });

        using var client = CreateNoCookieClient(timeFactory);
        using var createResp = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        var token = ExtractCookieValue(Assert.Single(createResp.Headers.GetValues("Set-Cookie")));

        fakeTime.Advance(TimeSpan.FromDays(20));

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        meRequest.Headers.Add("Cookie", $"et_guest={token}");
        using var meResp = await client.SendAsync(meRequest);

        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);
        var renewedCookie = Assert.Single(meResp.Headers.GetValues("Set-Cookie"));
        Assert.Equal(token, ExtractCookieValue(renewedCookie));
        Assert.Contains("max-age=2592000", renewedCookie, StringComparison.OrdinalIgnoreCase);

        using var meDoc = JsonDocument.Parse(await meResp.Content.ReadAsStringAsync());
        var expiresAt = meDoc.RootElement.GetProperty("expiresAt").GetDateTimeOffset();
        Assert.Equal(fakeTime.GetUtcNow() + TimeSpan.FromDays(30), expiresAt);
    }

    [Fact]
    public async Task Session_is_not_renewed_when_more_than_half_lifetime_left()
    {
        var start = new DateTimeOffset(2026, 12, 21, 7, 0, 0, TimeSpan.Zero);
        var fakeTime = new FakeTimeProvider(start);
        using var timeFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Users:GuestSession:CreatePermitPerMinute", "1000");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(fakeTime);
            });
        });

        using var client = CreateNoCookieClient(timeFactory);
        using var createResp = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        var token = ExtractCookieValue(Assert.Single(createResp.Headers.GetValues("Set-Cookie")));
        using var createDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
        var originalExpiry = createDoc.RootElement.GetProperty("expiresAt").GetDateTimeOffset();

        fakeTime.Advance(TimeSpan.FromDays(10));

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        meRequest.Headers.Add("Cookie", $"et_guest={token}");
        using var meResp = await client.SendAsync(meRequest);

        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);
        Assert.False(meResp.Headers.Contains("Set-Cookie"));
        using var meDoc = JsonDocument.Parse(await meResp.Content.ReadAsStringAsync());
        Assert.Equal(originalExpiry, meDoc.RootElement.GetProperty("expiresAt").GetDateTimeOffset());
        Assert.Equal(start + TimeSpan.FromDays(30), originalExpiry);
    }

    [Fact]
    public async Task Post_renews_cookie_when_less_than_half_lifetime_left()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 12, 21, 7, 0, 0, TimeSpan.Zero));
        using var timeFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Users:GuestSession:CreatePermitPerMinute", "1000");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(fakeTime);
            });
        });

        using var client = CreateNoCookieClient(timeFactory);
        using var createResp = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        var token = ExtractCookieValue(Assert.Single(createResp.Headers.GetValues("Set-Cookie")));

        fakeTime.Advance(TimeSpan.FromDays(20));

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users/guest-sessions");
        request.Headers.Add("Cookie", $"et_guest={token}");
        using var renewResp = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, renewResp.StatusCode);
        var renewedCookie = Assert.Single(renewResp.Headers.GetValues("Set-Cookie"));
        Assert.Equal(token, ExtractCookieValue(renewedCookie));
        Assert.Contains("max-age=2592000", renewedCookie, StringComparison.OrdinalIgnoreCase);
        using var renewDoc = JsonDocument.Parse(await renewResp.Content.ReadAsStringAsync());
        Assert.Equal(fakeTime.GetUtcNow() + TimeSpan.FromDays(30), renewDoc.RootElement.GetProperty("expiresAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task Cookie_is_secure_outside_development()
    {
        using var productionFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Users:GuestSession:CreatePermitPerMinute", "1000");
        });

        using var client = CreateNoCookieClient(productionFactory);
        using var response = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Create_is_rate_limited_per_ip_with_429()
    {
        using var limitedFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Users:GuestSession:CreatePermitPerMinute", "2");
        });

        using var client = CreateNoCookieClient(limitedFactory);
        using var r1 = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        using var r2 = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        var countAfterAllowed = await CountSessionsAsync(limitedFactory.Services);
        using var r3 = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);
        Assert.Equal(HttpStatusCode.Created, r2.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, r3.StatusCode);
        Assert.Equal("application/problem+json", r3.Content.Headers.ContentType?.MediaType);
        Assert.Equal(countAfterAllowed, await CountSessionsAsync(limitedFactory.Services));

        using var doc = JsonDocument.Parse(await r3.Content.ReadAsStringAsync());
        Assert.Equal("RATE_LIMITED", doc.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task InitialUsers_migration_creates_schema_and_rollback_drops_guest_sessions()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        var migrator = db.GetInfrastructure().GetRequiredService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>();

        try
        {
            await migrator.MigrateAsync();
            Assert.True(await TableExistsAsync(db, "guest_sessions"));
            Assert.True(await TableExistsAsync(db, "__ef_migrations_history"));

            await migrator.MigrateAsync("0");
            Assert.False(await TableExistsAsync(db, "guest_sessions"));
        }
        finally
        {
            await migrator.MigrateAsync();
        }
    }

    [Fact]
    public async Task Logs_do_not_contain_guest_token()
    {
        var logs = new List<string>();
        using var logFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Users:GuestSession:CreatePermitPerMinute", "1000");
            builder.ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddProvider(new ListLoggerProvider(logs));
                logging.SetMinimumLevel(LogLevel.Debug);
            });
        });

        using var client = CreateNoCookieClient(logFactory);
        using var createResp = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        var token = ExtractCookieValue(Assert.Single(createResp.Headers.GetValues("Set-Cookie")));

        using var createDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
        var guestId = createDoc.RootElement.GetProperty("guestId").GetString();
        Assert.True(Users.Domain.GuestToken.TryHash(token, out var hash));
        var hashHex = Convert.ToHexString(hash);
        var hashBase64 = Convert.ToBase64String(hash);

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        meRequest.Headers.Add("Cookie", $"et_guest={token}");
        using var _ = await client.SendAsync(meRequest);

        Assert.NotEmpty(logs);
        Assert.Contains(logs, line => line.Contains(guestId!, StringComparison.Ordinal));
        Assert.All(logs, line =>
        {
            Assert.DoesNotContain(token, line, StringComparison.Ordinal);
            Assert.DoesNotContain(hashHex, line, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(hashBase64, line, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData("0")]
    [InlineData("366")]
    public void Fails_fast_when_guest_session_lifetime_out_of_range(string lifetimeDays)
    {
        using var invalidFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Users:GuestSession:LifetimeDays", lifetimeDays);
        });

        var ex = Assert.Throws<OptionsValidationException>(() => invalidFactory.CreateClient());
        Assert.Contains("LifetimeDays", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1001")]
    public void Fails_fast_when_create_permit_out_of_range(string permit)
    {
        using var invalidFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Users:GuestSession:CreatePermitPerMinute", permit);
        });

        var ex = Assert.Throws<OptionsValidationException>(() => invalidFactory.CreateClient());
        Assert.Contains("CreatePermitPerMinute", ex.Message, StringComparison.Ordinal);
    }

    private static HttpClient CreateNoCookieClient(WebApplicationFactory<Program> targetFactory) =>
        targetFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static string ExtractCookieValue(string setCookieHeader)
    {
        var firstPart = setCookieHeader.Split(';', 2)[0];
        return firstPart["et_guest=".Length..];
    }

    private static async Task AssertGuestSessionRequiredAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("stack", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", body, StringComparison.Ordinal);
        using var doc = JsonDocument.Parse(body);
        Assert.Equal("GUEST_SESSION_REQUIRED", doc.RootElement.GetProperty("code").GetString());
    }

    private static async Task<int> CountSessionsAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        return await db.GuestSessions.CountAsync();
    }

    private static async Task<bool> TableExistsAsync(UsersDbContext db, string tableName)
    {
        var matches = await db.Database
            .SqlQueryRaw<int>(
                """
                SELECT 1 AS "Value"
                FROM information_schema.tables
                WHERE table_schema = 'users' AND table_name = {0}
                """,
                tableName)
            .ToListAsync();
        return matches.Count > 0;
    }

    private sealed class ListLoggerProvider(List<string> logs) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new ListLogger(logs);

        public void Dispose()
        {
        }
    }

    private sealed class ListLogger(List<string> logs) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            logs.Add(formatter(state, exception));
        }
    }
}
