using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Conversations.Application.Ports;
using Conversations.Infrastructure;
using Conversations.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.AgentClient;
using Users;
using Xunit;

namespace Host.Tests;

public sealed class ConversationEndpointTests(EasyTravelApiFactory factory)
    : IClassFixture<EasyTravelApiFactory>, IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await UsersModule.ApplyMigrationsAsync(factory.Services);
        await ConversationsInfrastructureModule.ApplyMigrationsAsync(factory.Services);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Create_stream_and_get_conversation_round_trip()
    {
        var stubGateway = new StubAgentChatGateway
        {
            Chunks =
            [
                new ChatStreamChunk.Delta("Chào bạn, "),
                new ChatStreamChunk.Delta("Hà Nội đẹp lắm."),
                new ChatStreamChunk.Done("stop"),
            ],
        };
        using var appFactory = CreateFactoryWithGateway(stubGateway);
        using var client = CreateNoCookieClient(appFactory);
        var cookie = await CreateGuestCookieAsync(client);

        var conversationId = await CreateConversationAsync(client, cookie);

        using var streamReq = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = JsonContent.Create(new { content = "Gợi ý đi chơi Hà Nội" }),
        };
        streamReq.Headers.Add("Cookie", cookie);
        using var streamResp = await client.SendAsync(streamReq);

        Assert.Equal(HttpStatusCode.OK, streamResp.StatusCode);
        Assert.StartsWith("text/event-stream", streamResp.Content.Headers.ContentType?.MediaType, StringComparison.Ordinal);
        var sseBody = await streamResp.Content.ReadAsStringAsync();
        Assert.Contains("event: delta", sseBody, StringComparison.Ordinal);
        Assert.Contains("event: done", sseBody, StringComparison.Ordinal);

        using var getReq = new HttpRequestMessage(HttpMethod.Get, $"/api/conversations/{conversationId}");
        getReq.Headers.Add("Cookie", cookie);
        using var getResp = await client.SendAsync(getReq);
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        using var doc = JsonDocument.Parse(await getResp.Content.ReadAsStringAsync());
        var messages = doc.RootElement.GetProperty("messages");
        Assert.Equal(2, messages.GetArrayLength());
        Assert.Equal("user", messages[0].GetProperty("role").GetString());
        Assert.Equal("assistant", messages[1].GetProperty("role").GetString());
        Assert.Equal("Chào bạn, Hà Nội đẹp lắm.", messages[1].GetProperty("content").GetString());
        Assert.Equal("Gợi ý đi chơi Hà Nội", doc.RootElement.GetProperty("title").GetString());

        // Turn 2 sends history to Agent
        using var turn2Req = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = JsonContent.Create(new { content = "Thêm quán ăn ngon nhé" }),
        };
        turn2Req.Headers.Add("Cookie", cookie);
        using var turn2Resp = await client.SendAsync(turn2Req);
        _ = await turn2Resp.Content.ReadAsStringAsync();

        Assert.NotNull(stubGateway.LastMessages);
        Assert.Equal(3, stubGateway.LastMessages.Count);
        Assert.Equal("Gợi ý đi chơi Hà Nội", stubGateway.LastMessages[0].Content);
        Assert.Equal("Chào bạn, Hà Nội đẹp lắm.", stubGateway.LastMessages[1].Content);
        Assert.Equal("Thêm quán ăn ngon nhé", stubGateway.LastMessages[2].Content);
    }

    [Fact]
    public async Task Agent_error_emits_sse_error_and_does_not_persist_assistant_message()
    {
        var stubGateway = new StubAgentChatGateway
        {
            Chunks = [new ChatStreamChunk.Error("LLM_TIMEOUT", "Trợ lý phản hồi quá lâu.", true)],
        };
        using var appFactory = CreateFactoryWithGateway(stubGateway);
        using var client = CreateNoCookieClient(appFactory);
        var cookie = await CreateGuestCookieAsync(client);
        var conversationId = await CreateConversationAsync(client, cookie);

        using var streamReq = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = JsonContent.Create(new { content = "Xin chào" }),
        };
        streamReq.Headers.Add("Cookie", cookie);
        using var streamResp = await client.SendAsync(streamReq);
        var body = await streamResp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, streamResp.StatusCode);
        Assert.Contains("event: error", body, StringComparison.Ordinal);
        Assert.Contains("LLM_TIMEOUT", body, StringComparison.Ordinal);

        using var getReq = new HttpRequestMessage(HttpMethod.Get, $"/api/conversations/{conversationId}");
        getReq.Headers.Add("Cookie", cookie);
        using var getResp = await client.SendAsync(getReq);
        using var doc = JsonDocument.Parse(await getResp.Content.ReadAsStringAsync());
        Assert.Equal(1, doc.RootElement.GetProperty("messages").GetArrayLength());
    }

    [Fact]
    public async Task Other_guest_gets_404_on_get_and_stream()
    {
        using var appFactory = CreateFactoryWithGateway(new StubAgentChatGateway());
        using var client = CreateNoCookieClient(appFactory);
        var guestA = await CreateGuestCookieAsync(client);
        var guestB = await CreateGuestCookieAsync(client);
        var conversationId = await CreateConversationAsync(client, guestA);

        using var getReq = new HttpRequestMessage(HttpMethod.Get, $"/api/conversations/{conversationId}");
        getReq.Headers.Add("Cookie", guestB);
        using var getResp = await client.SendAsync(getReq);
        await AssertProblemCodeAsync(getResp, HttpStatusCode.NotFound, "CONVERSATION_NOT_FOUND");

        using var streamReq = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = JsonContent.Create(new { content = "Sneaky" }),
        };
        streamReq.Headers.Add("Cookie", guestB);
        using var streamResp = await client.SendAsync(streamReq);
        await AssertProblemCodeAsync(streamResp, HttpStatusCode.NotFound, "CONVERSATION_NOT_FOUND");
    }

    [Fact]
    public async Task Unauthenticated_requests_return_401()
    {
        using var client = CreateNoCookieClient(factory);
        using var resp = await client.PostAsync(new Uri("/api/conversations", UriKind.Relative), null);
        await AssertProblemCodeAsync(resp, HttpStatusCode.Unauthorized, "GUEST_SESSION_REQUIRED");

        var id = Guid.CreateVersion7();
        using var getResp = await client.GetAsync(new Uri($"/api/conversations/{id}", UriKind.Relative));
        await AssertProblemCodeAsync(getResp, HttpStatusCode.Unauthorized, "GUEST_SESSION_REQUIRED");

        using var streamResp = await client.PostAsJsonAsync(
            new Uri($"/api/conversations/{id}/messages/stream", UriKind.Relative),
            new { content = "Xin chào" });
        await AssertProblemCodeAsync(streamResp, HttpStatusCode.Unauthorized, "GUEST_SESSION_REQUIRED");
    }

    [Fact]
    public async Task Blank_message_returns_400_problem_details()
    {
        using var appFactory = CreateFactoryWithGateway(new StubAgentChatGateway());
        using var client = CreateNoCookieClient(appFactory);
        var cookie = await CreateGuestCookieAsync(client);
        var conversationId = await CreateConversationAsync(client, cookie);

        using var streamReq = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = new StringContent("{\"content\":\"   \"}", Encoding.UTF8, "application/json"),
        };
        streamReq.Headers.Add("Cookie", cookie);
        using var resp = await client.SendAsync(streamReq);

        await AssertProblemCodeAsync(resp, HttpStatusCode.BadRequest, "INVALID_MESSAGE");
    }

    [Fact]
    public async Task Message_over_4000_chars_returns_400_without_opening_stream()
    {
        var stubGateway = new StubAgentChatGateway();
        using var appFactory = CreateFactoryWithGateway(stubGateway);
        using var client = CreateNoCookieClient(appFactory);
        var cookie = await CreateGuestCookieAsync(client);
        var conversationId = await CreateConversationAsync(client, cookie);

        using var streamReq = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = JsonContent.Create(new { content = new string('a', 4001) }),
        };
        streamReq.Headers.Add("Cookie", cookie);
        using var resp = await client.SendAsync(streamReq);

        await AssertProblemCodeAsync(resp, HttpStatusCode.BadRequest, "INVALID_MESSAGE");
        Assert.Null(stubGateway.LastMessages);
    }

    [Fact]
    public async Task Stream_forwards_context_event_and_get_returns_trip_context()
    {
        var ctx = Conversations.Domain.TripContext.Create(
            "Hà Nội", 2, 3_000_000, Conversations.Domain.PartyType.Solo, 1, 1,
            Conversations.Domain.TripContextStatus.Ready, []).Value;
        var stubGateway = new StubAgentChatGateway
        {
            Chunks =
            [
                new ChatStreamChunk.Context("plan_trip", ctx, []),
                new ChatStreamChunk.Delta("Lịch trình."),
                new ChatStreamChunk.Done("stop"),
            ],
        };
        using var appFactory = CreateFactoryWithGateway(stubGateway);
        using var client = CreateNoCookieClient(appFactory);
        var cookie = await CreateGuestCookieAsync(client);
        var conversationId = await CreateConversationAsync(client, cookie);

        using var streamReq = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = JsonContent.Create(new { content = "Đi Hà Nội 2 ngày" }),
        };
        streamReq.Headers.Add("Cookie", cookie);
        using var streamResp = await client.SendAsync(streamReq);
        var sseBody = await streamResp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, streamResp.StatusCode);
        Assert.Contains("event: context", sseBody, StringComparison.Ordinal);
        Assert.True(sseBody.IndexOf("event: context", StringComparison.Ordinal) < sseBody.IndexOf("event: delta", StringComparison.Ordinal));

        using var getReq = new HttpRequestMessage(HttpMethod.Get, $"/api/conversations/{conversationId}");
        getReq.Headers.Add("Cookie", cookie);
        using var getResp = await client.SendAsync(getReq);
        using var doc = JsonDocument.Parse(await getResp.Content.ReadAsStringAsync());
        var tc = doc.RootElement.GetProperty("tripContext");
        Assert.Equal("Hà Nội", tc.GetProperty("destination").GetString());
        Assert.Equal(2, tc.GetProperty("durationDays").GetInt32());
        Assert.Equal(3_000_000, tc.GetProperty("budgetVnd").GetInt64());
        Assert.Equal("ready", tc.GetProperty("status").GetString());

        using var turn2Req = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = JsonContent.Create(new { content = "Thêm quán cà phê" }),
        };
        turn2Req.Headers.Add("Cookie", cookie);
        using var turn2Resp = await client.SendAsync(turn2Req);
        _ = await turn2Resp.Content.ReadAsStringAsync();

        Assert.NotNull(stubGateway.LastTripContext);
        Assert.Equal("Hà Nội", stubGateway.LastTripContext.Destination);
        Assert.Equal(3_000_000, stubGateway.LastTripContext.BudgetVnd);
    }

    [Fact]
    public async Task Context_not_saved_when_agent_errors()
    {
        var ctx = Conversations.Domain.TripContext.Create(
            "Hà Nội", 2, null, null, null, 1,
            Conversations.Domain.TripContextStatus.Collecting, []).Value;
        var stubGateway = new StubAgentChatGateway
        {
            Chunks =
            [
                new ChatStreamChunk.Context("plan_trip", ctx, ["budget", "party"]),
                new ChatStreamChunk.Error("LLM_TIMEOUT", "Quá lâu", true),
            ],
        };
        using var appFactory = CreateFactoryWithGateway(stubGateway);
        using var client = CreateNoCookieClient(appFactory);
        var cookie = await CreateGuestCookieAsync(client);
        var conversationId = await CreateConversationAsync(client, cookie);

        using var streamReq = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = JsonContent.Create(new { content = "Đi Hà Nội 2 ngày" }),
        };
        streamReq.Headers.Add("Cookie", cookie);
        using var streamResp = await client.SendAsync(streamReq);
        _ = await streamResp.Content.ReadAsStringAsync();

        using var getReq = new HttpRequestMessage(HttpMethod.Get, $"/api/conversations/{conversationId}");
        getReq.Headers.Add("Cookie", cookie);
        using var getResp = await client.SendAsync(getReq);
        using var doc = JsonDocument.Parse(await getResp.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("tripContext").ValueKind);
    }

    [Fact]
    public async Task Invalid_context_from_agent_is_ignored_and_reply_saved()
    {
        var sse =
            "event: context\n" +
            "data: {\"intent\":\"plan_trip\",\"tripContext\":{\"destination\":\"Đà Lạt\",\"durationDays\":2,\"budgetVnd\":3000000,\"partyType\":\"solo\",\"partySize\":1,\"clarificationRounds\":1,\"status\":\"ready\",\"assumedSlots\":[]},\"missingSlots\":[]}\n\n" +
            "event: delta\n" +
            "data: {\"text\":\"Vẫn trả lời.\"}\n\n" +
            "event: done\n" +
            "data: {\"finishReason\":\"stop\"}\n\n";

        using var appFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.Configure<HttpClientFactoryOptions>(AgentClient.HttpClientName, options =>
                {
                    options.HttpMessageHandlerBuilderActions.Add(httpBuilder =>
                    {
                        httpBuilder.PrimaryHandler = new StubSseHandler(sse);
                    });
                });
            });
        });

        using var client = CreateNoCookieClient(appFactory);
        var cookie = await CreateGuestCookieAsync(client);
        var conversationId = await CreateConversationAsync(client, cookie);

        using var streamReq = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = JsonContent.Create(new { content = "Đi Đà Lạt 2 ngày" }),
        };
        streamReq.Headers.Add("Cookie", cookie);
        using var streamResp = await client.SendAsync(streamReq);
        var body = await streamResp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, streamResp.StatusCode);
        Assert.DoesNotContain("event: context", body, StringComparison.Ordinal);
        Assert.Contains("event: delta", body, StringComparison.Ordinal);
        Assert.Contains("event: done", body, StringComparison.Ordinal);

        using var getReq = new HttpRequestMessage(HttpMethod.Get, $"/api/conversations/{conversationId}");
        getReq.Headers.Add("Cookie", cookie);
        using var getResp = await client.SendAsync(getReq);
        using var doc = JsonDocument.Parse(await getResp.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("tripContext").ValueKind);
        Assert.Equal(2, doc.RootElement.GetProperty("messages").GetArrayLength());
        Assert.Equal("Vẫn trả lời.", doc.RootElement.GetProperty("messages")[1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task AddTripContext_migration_rollback_drops_column()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ConversationsDbContext>();
        var migrator = db.GetInfrastructure().GetRequiredService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>();

        try
        {
            await migrator.MigrateAsync();
            Assert.True(await ColumnExistsAsync(db, "trip_context"));

            await migrator.MigrateAsync("20261221105005_InitialConversations");
            Assert.False(await ColumnExistsAsync(db, "trip_context"));
            Assert.True(await TableExistsAsync(db, "conversations"));
        }
        finally
        {
            await migrator.MigrateAsync();
        }
    }

    [Fact]
    public async Task Logs_do_not_contain_trip_slot_values()
    {
        var logs = new ConcurrentQueue<string>();
        var ctx = Conversations.Domain.TripContext.Create(
            "Hà Nội", 2, 9_876_543, Conversations.Domain.PartyType.Solo, 1, 1,
            Conversations.Domain.TripContextStatus.Ready, []).Value;
        var stubGateway = new StubAgentChatGateway
        {
            Chunks =
            [
                new ChatStreamChunk.Context("plan_trip", ctx, []),
                new ChatStreamChunk.Delta("Lịch trình."),
                new ChatStreamChunk.Done("stop"),
            ],
        };

        using var appFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAgentChatGateway>();
                services.AddScoped<IAgentChatGateway>(_ => stubGateway);
            });
            builder.ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddProvider(new ListLoggerProvider(logs));
                logging.SetMinimumLevel(LogLevel.Information);
            });
        });

        using var client = CreateNoCookieClient(appFactory);
        var cookie = await CreateGuestCookieAsync(client);
        var conversationId = await CreateConversationAsync(client, cookie);

        using var streamReq = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = JsonContent.Create(new { content = "Đi Hà Nội 2 ngày ngân sách riêng" }),
        };
        streamReq.Headers.Add("Cookie", cookie);
        using var resp = await client.SendAsync(streamReq);
        _ = await resp.Content.ReadAsStringAsync();

        var snapshot = logs.ToArray();
        Assert.NotEmpty(snapshot);
        Assert.Contains(snapshot, line => line.Contains("plan_trip", StringComparison.Ordinal));
        Assert.All(snapshot, line =>
        {
            Assert.DoesNotContain("9876543", line, StringComparison.Ordinal);
            Assert.DoesNotContain("Hà Nội", line, StringComparison.Ordinal);
            Assert.DoesNotContain("Đi Hà Nội 2 ngày ngân sách riêng", line, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task Non_json_content_type_returns_415()
    {
        using var appFactory = CreateFactoryWithGateway(new StubAgentChatGateway());
        using var client = CreateNoCookieClient(appFactory);
        var cookie = await CreateGuestCookieAsync(client);
        var conversationId = await CreateConversationAsync(client, cookie);

        using var streamReq = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = new StringContent("{\"content\":\"Xin chào\"}", Encoding.UTF8, "text/plain"),
        };
        streamReq.Headers.Add("Cookie", cookie);
        using var resp = await client.SendAsync(streamReq);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, resp.StatusCode);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("51")]
    public void Fails_fast_when_history_window_out_of_range(string value)
    {
        using var invalidFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Conversations:HistoryWindowSize", value);
        });

        var ex = Assert.Throws<OptionsValidationException>(() => invalidFactory.CreateClient());
        Assert.Contains("HistoryWindowSize", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InitialConversations_migration_creates_schema_and_rollback_drops_tables()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ConversationsDbContext>();
        var migrator = db.GetInfrastructure().GetRequiredService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>();

        try
        {
            await migrator.MigrateAsync();
            Assert.True(await TableExistsAsync(db, "conversations"));
            Assert.True(await TableExistsAsync(db, "messages"));
            Assert.True(await TableExistsAsync(db, "__ef_migrations_history"));

            await migrator.MigrateAsync("0");
            Assert.False(await TableExistsAsync(db, "conversations"));
            Assert.False(await TableExistsAsync(db, "messages"));
        }
        finally
        {
            await migrator.MigrateAsync();
        }
    }

    [Fact]
    public async Task Logs_do_not_contain_message_content()
    {
        var logs = new ConcurrentQueue<string>();
        var secretUserMsg = "SUPER_PRIVATE_USER_CONTENT_98765";
        var secretReply = "SUPER_PRIVATE_ASSISTANT_REPLY_54321";
        var stubGateway = new StubAgentChatGateway
        {
            Chunks = [new ChatStreamChunk.Delta(secretReply), new ChatStreamChunk.Done("stop")],
        };

        using var appFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAgentChatGateway>();
                services.AddScoped<IAgentChatGateway>(_ => stubGateway);
            });
            builder.ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddProvider(new ListLoggerProvider(logs));
                logging.SetMinimumLevel(LogLevel.Information);
            });
        });

        using var client = CreateNoCookieClient(appFactory);
        var cookie = await CreateGuestCookieAsync(client);
        var conversationId = await CreateConversationAsync(client, cookie);

        using var streamReq = new HttpRequestMessage(HttpMethod.Post, $"/api/conversations/{conversationId}/messages/stream")
        {
            Content = JsonContent.Create(new { content = secretUserMsg }),
        };
        streamReq.Headers.Add("Cookie", cookie);
        using var resp = await client.SendAsync(streamReq);
        _ = await resp.Content.ReadAsStringAsync();

        var snapshot = logs.ToArray();
        Assert.NotEmpty(snapshot);
        Assert.Contains(snapshot, line => line.Contains(conversationId.ToString(), StringComparison.Ordinal));
        Assert.All(snapshot, line =>
        {
            Assert.DoesNotContain(secretUserMsg, line, StringComparison.Ordinal);
            Assert.DoesNotContain(secretReply, line, StringComparison.Ordinal);
        });
    }

    private WebApplicationFactory<Program> CreateFactoryWithGateway(IAgentChatGateway gateway) =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAgentChatGateway>();
                services.AddScoped<IAgentChatGateway>(_ => gateway);
            });
        });

    private static HttpClient CreateNoCookieClient(WebApplicationFactory<Program> targetFactory) =>
        targetFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static async Task<string> CreateGuestCookieAsync(HttpClient client)
    {
        using var resp = await client.PostAsync(new Uri("/api/users/guest-sessions", UriKind.Relative), null);
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var setCookie = Assert.Single(resp.Headers.GetValues("Set-Cookie"));
        return setCookie.Split(';', 2)[0];
    }

    private static async Task<Guid> CreateConversationAsync(HttpClient client, string cookie)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/conversations");
        req.Headers.Add("Cookie", cookie);
        using var resp = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("conversationId").GetGuid();
    }

    private sealed class StubAgentChatGateway : IAgentChatGateway
    {
        public List<ChatStreamChunk> Chunks { get; set; } = [];

        public IReadOnlyList<GatewayMessage>? LastMessages { get; private set; }

        public Conversations.Domain.TripContext? LastTripContext { get; private set; }

        public async IAsyncEnumerable<ChatStreamChunk> StreamReplyAsync(
            Guid conversationId,
            IReadOnlyList<GatewayMessage> messages,
            Conversations.Domain.TripContext? tripContext,
            string? requestId,
            [EnumeratorCancellation] CancellationToken ct)
        {
            LastMessages = messages;
            LastTripContext = tripContext;
            await Task.Yield();
            foreach (var chunk in Chunks)
            {
                yield return chunk;
            }
        }
    }

    private static async Task AssertProblemCodeAsync(
        HttpResponseMessage response,
        HttpStatusCode statusCode,
        string code)
    {
        Assert.Equal(statusCode, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("stack", body, StringComparison.OrdinalIgnoreCase);
        using var doc = JsonDocument.Parse(body);
        Assert.Equal(code, doc.RootElement.GetProperty("code").GetString());
    }

    private static async Task<bool> ColumnExistsAsync(ConversationsDbContext db, string columnName)
    {
        var matches = await db.Database
            .SqlQueryRaw<int>(
                """
                SELECT 1 AS "Value"
                FROM information_schema.columns
                WHERE table_schema = 'conversations'
                  AND table_name = 'conversations'
                  AND column_name = {0}
                """,
                columnName)
            .ToListAsync();
        return matches.Count > 0;
    }

    private sealed class StubSseHandler(string sse) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            _ = (request, cancellationToken);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(sse, Encoding.UTF8, "text/event-stream"),
            });
        }
    }

    private static async Task<bool> TableExistsAsync(ConversationsDbContext db, string tableName)
    {
        var matches = await db.Database
            .SqlQueryRaw<int>(
                """
                SELECT 1 AS "Value"
                FROM information_schema.tables
                WHERE table_schema = 'conversations' AND table_name = {0}
                """,
                tableName)
            .ToListAsync();
        return matches.Count > 0;
    }

    private sealed class ListLoggerProvider(ConcurrentQueue<string> logs) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new ListLogger(logs);

        public void Dispose()
        {
        }
    }

    private sealed class ListLogger(ConcurrentQueue<string> logs) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) => logs.Enqueue(formatter(state, exception));
    }
}
