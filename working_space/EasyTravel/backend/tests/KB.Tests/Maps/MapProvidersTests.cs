using System.Net;
using System.Text;
using KB.Application.Maps;
using KB.Domain.Maps;
using KB.Infrastructure.Maps;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace KB.Tests.Maps;

public sealed class MapProvidersTests
{
    private static readonly GeoPoint Hanoi = new(21.0285, 105.8542);
    private static readonly GeoPoint Mausoleum = new(21.0368, 105.8346);

    [Fact]
    public async Task Goong_autocomplete_sends_bias_radius_and_session_token()
    {
        Uri? captured = null;
        using var handler = new StubHandler(req =>
        {
            captured = req.RequestUri;
            return Json(HttpStatusCode.OK, """
                {"status":"OK","predictions":[{"place_id":"p1","description":"Hồ Hoàn Kiếm, Hà Nội","structured_formatting":{"main_text":"Hồ Hoàn Kiếm","secondary_text":"Hà Nội"}}]}
                """);
        });
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://rsapi.goong.io/") };
        var provider = new GoongMapProvider(client, Options.Create(new MapsOptions { GoongApiKey = "k" }));

        var results = await provider.AutocompleteAsync("hoan kiem", Hanoi, 50, "tok-1", CancellationToken.None);

        Assert.Single(results);
        Assert.Equal("Hồ Hoàn Kiếm", results[0].MainText);
        Assert.NotNull(captured);
        Assert.Contains("radius=50", captured!.Query, StringComparison.Ordinal);
        Assert.Contains("sessiontoken=tok-1", captured.Query, StringComparison.Ordinal);
        Assert.Contains("location=21.0285%2C105.8542", captured.Query, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, ProviderFailureKind.Auth)]
    [InlineData(HttpStatusCode.Forbidden, ProviderFailureKind.Auth)]
    [InlineData(HttpStatusCode.PaymentRequired, ProviderFailureKind.Quota)]
    [InlineData(HttpStatusCode.TooManyRequests, ProviderFailureKind.RateLimited)]
    [InlineData(HttpStatusCode.InternalServerError, ProviderFailureKind.Transient)]
    [InlineData(HttpStatusCode.BadRequest, ProviderFailureKind.BadRequest)]
    [InlineData(HttpStatusCode.Conflict, ProviderFailureKind.BadRequest)]
    [InlineData(HttpStatusCode.UnprocessableEntity, ProviderFailureKind.BadRequest)]
    public async Task Goong_maps_http_status_to_failure_kind(HttpStatusCode status, ProviderFailureKind expected)
    {
        using var handler = new StubHandler(_ => Json(status, "{}"));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://rsapi.goong.io/") };
        var provider = new GoongMapProvider(client, Options.Create(new MapsOptions { GoongApiKey = "k" }));

        var ex = await Assert.ThrowsAsync<ProviderException>(() => provider.GeocodeAsync("Hanoi", CancellationToken.None));
        Assert.Equal(expected, ex.Kind);
    }

    [Fact]
    public async Task Goong_over_query_limit_body_maps_to_quota()
    {
        using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, """{"status":"OVER_QUERY_LIMIT"}"""));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://rsapi.goong.io/") };
        var provider = new GoongMapProvider(client, Options.Create(new MapsOptions { GoongApiKey = "k" }));

        var ex = await Assert.ThrowsAsync<ProviderException>(() => provider.GeocodeAsync("Hanoi", CancellationToken.None));
        Assert.Equal(ProviderFailureKind.Quota, ex.Kind);
    }

    [Fact]
    public async Task Goong_malformed_json_maps_to_transient()
    {
        using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, "{bad json"));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://rsapi.goong.io/") };
        var provider = new GoongMapProvider(client, Options.Create(new MapsOptions { GoongApiKey = "k" }));

        var ex = await Assert.ThrowsAsync<ProviderException>(() => provider.GetPlaceAsync("p1", null, CancellationToken.None));
        Assert.Equal(ProviderFailureKind.Transient, ex.Kind);
    }

    [Fact]
    public void Maps_options_default_timeout_is_five_seconds()
    {
        Assert.Equal(5, new MapsOptions().TimeoutSeconds);
    }

    [Fact]
    public async Task Goong_http_timeout_maps_to_transient()
    {
        using var handler = new DelayHandler();
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://rsapi.goong.io/"),
            Timeout = TimeSpan.FromMilliseconds(50),
        };
        var provider = new GoongMapProvider(client, Options.Create(new MapsOptions { GoongApiKey = "k" }));

        var ex = await Assert.ThrowsAsync<ProviderException>(() => provider.GeocodeAsync("Hanoi", CancellationToken.None));
        Assert.Equal(ProviderFailureKind.Transient, ex.Kind);
    }

    [Fact]
    public async Task Osm_sends_user_agent_and_osrm_swaps_lat_lng()
    {
        string? capturedUserAgent = null;
        Uri? capturedOsrm = null;

        using var nomHandler = new StubHandler(req =>
        {
            capturedUserAgent = req.Headers.UserAgent.ToString();
            return Json(HttpStatusCode.OK, """{"display_name":"Hồ Hoàn Kiếm","lat":"21.0285","lon":"105.8542"}""");
        });
        using var osrmHandler = new StubHandler(req =>
        {
            capturedOsrm = req.RequestUri;
            return Json(HttpStatusCode.OK, """{"routes":[{"distance":2310.4,"duration":540.2,"geometry":"poly"}]}""");
        });

        var factory = new TestHttpClientFactory(new Dictionary<string, HttpClient>(StringComparer.Ordinal)
        {
            [OsmFallbackProvider.NominatimClientName] = new(nomHandler) { BaseAddress = new Uri("https://nominatim.openstreetmap.org/") },
            [OsmFallbackProvider.OsrmClientName] = new(osrmHandler) { BaseAddress = new Uri("https://router.project-osrm.org/") },
        });
        var fakeTime = new FakeTimeProvider();
        var provider = new OsmFallbackProvider(
            factory,
            Options.Create(new MapsOptions { ContactEmail = "ops@example.com" }),
            new OsmRequestThrottle(fakeTime));

        var rev = await provider.ReverseGeocodeAsync(Hanoi, CancellationToken.None);
        fakeTime.Advance(TimeSpan.FromSeconds(1));
        var route = await provider.RouteAsync(Hanoi, Mausoleum, CancellationToken.None);

        Assert.NotNull(rev);
        Assert.Equal("Hồ Hoàn Kiếm", rev!.Address);
        Assert.Contains("ops@example.com", capturedUserAgent!, StringComparison.Ordinal);

        Assert.NotNull(route);
        Assert.Equal(2310, route!.DistanceMeters);
        Assert.Contains("/105.8542,21.0285;105.8346,21.0368", capturedOsrm!.PathAndQuery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Throttle_gives_up_after_max_wait()
    {
        var time = new FakeTimeProvider();
        var throttle = new OsmRequestThrottle(time);

        Assert.True(await throttle.TryAcquireAsync(TimeSpan.FromSeconds(1), CancellationToken.None));
        // Second call immediately waits 1s; third call needs 2s > maxWait (1s) so fails immediately.
        var pending = throttle.TryAcquireAsync(TimeSpan.FromSeconds(1), CancellationToken.None);
        Assert.False(await throttle.TryAcquireAsync(TimeSpan.FromSeconds(1), CancellationToken.None));
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(await pending);
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(handler(request));
    }

    private sealed class DelayHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    private sealed class TestHttpClientFactory(Dictionary<string, HttpClient> clients) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => clients[name];
    }
}
