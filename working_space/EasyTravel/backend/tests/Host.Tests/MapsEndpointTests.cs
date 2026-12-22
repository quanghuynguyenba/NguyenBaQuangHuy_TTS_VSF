using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using KB.Application.Maps;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Shared.Kernel.Security;
using Users;
using Xunit;

namespace Host.Tests;

public sealed class MapsEndpointTests(EasyTravelApiFactory factory) : IClassFixture<EasyTravelApiFactory>, IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await UsersModule.ApplyMigrationsAsync(factory.Services);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = factory.CreateClient();
        var response = await client.PostAsync("/api/users/guest-sessions", null);
        response.EnsureSuccessStatusCode();
        return client;
    }

    [Fact]
    public async Task Maps_endpoints_require_guest_session()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/kb/maps/autocomplete?input=hoan+kiem");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Autocomplete_returns_normalized_predictions_and_short_input_makes_no_call()
    {
        var client = await CreateAuthenticatedClientAsync();
        factory.GoongHandler.Requests.Clear();

        var emptyResp = await client.GetAsync("/api/kb/maps/autocomplete?input=hn");
        Assert.Equal(HttpStatusCode.OK, emptyResp.StatusCode);
        Assert.Empty(factory.GoongHandler.Requests);

        factory.GoongHandler.Respond = _ => StubMapsHandler.JsonResponse(
            HttpStatusCode.OK,
            """{"status":"OK","predictions":[{"place_id":"p1","description":"Hồ Hoàn Kiếm, Hà Nội","structured_formatting":{"main_text":"Hồ Hoàn Kiếm","secondary_text":"Hà Nội"}}]}""");

        var resp = await client.GetAsync("/api/kb/maps/autocomplete?input=hoan+kiem");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        Assert.Equal("goong", doc.RootElement.GetProperty("provider").GetString());
        Assert.Equal("Hồ Hoàn Kiếm", doc.RootElement.GetProperty("predictions")[0].GetProperty("mainText").GetString());
    }

    [Fact]
    public async Task Reverse_geocode_invalid_coordinates_returns_400()
    {
        var client = await CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/kb/maps/reverse-geocode?lat=50&lng=10");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("INVALID_COORDINATES", doc.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Internal_route_requires_internal_token()
    {
        var client = factory.CreateClient();

        var missing = await client.GetAsync("/internal/kb/maps/route?origin=21.0285,105.8542&destination=21.0368,105.8346");
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);

        using var wrongReq = new HttpRequestMessage(
            HttpMethod.Get,
            "/internal/kb/maps/route?origin=21.0285,105.8542&destination=21.0368,105.8346");
        wrongReq.Headers.Add(InternalAccess.HeaderName, "wrong-token");
        var wrong = await client.SendAsync(wrongReq);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);

        factory.GoongHandler.Respond = _ => StubMapsHandler.JsonResponse(
            HttpStatusCode.OK,
            """{"status":"OK","routes":[{"legs":[{"distance":{"value":2310},"duration":{"value":540}}],"overview_polyline":{"points":"abc"}}]}""");

        using var okReq = new HttpRequestMessage(
            HttpMethod.Get,
            "/internal/kb/maps/route?origin=21.0285,105.8542&destination=21.0368,105.8346");
        okReq.Headers.Add(InternalAccess.HeaderName, "test-internal-token");
        var ok = await client.SendAsync(okReq);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);

        var body = await ok.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2310, body.GetProperty("distanceMeters").GetInt32());
        Assert.Equal("goong", body.GetProperty("provider").GetString());
    }

    [Fact]
    public async Task Reverse_geocode_falls_back_to_nominatim_and_health_reports_degraded_when_goong_returns_402()
    {
        var client = await CreateAuthenticatedClientAsync();
        factory.GoongHandler.Respond = _ => StubMapsHandler.JsonResponse(HttpStatusCode.PaymentRequired, "{}");
        factory.NominatimHandler.Respond = _ => StubMapsHandler.JsonResponse(
            HttpStatusCode.OK,
            """{"display_name":"Quận Hoàn Kiếm, Hà Nội","lat":"21.0285","lon":"105.8542"}""");

        try
        {
            var resp = await client.GetAsync("/api/kb/maps/reverse-geocode?lat=21.0285&lng=105.8542");
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            Assert.Equal("osm", doc.RootElement.GetProperty("provider").GetString());
            Assert.Contains("test@example.com", factory.NominatimHandler.Requests[^1].UserAgent, StringComparison.Ordinal);

            var healthResp = await client.GetAsync("/api/health");
            using var healthDoc = JsonDocument.Parse(await healthResp.Content.ReadAsStringAsync());
            Assert.Equal("Degraded", healthDoc.RootElement.GetProperty("status").GetString());
            Assert.NotEqual("Healthy", healthDoc.RootElement.GetProperty("checks").GetProperty("maps").GetString());
        }
        finally
        {
            factory.Services.GetRequiredService<GoongCircuitBreaker>().RecordSuccess();
        }
    }

    [Fact]
    public async Task Place_detail_not_found_returns_404_code()
    {
        var client = await CreateAuthenticatedClientAsync();
        factory.GoongHandler.Respond = _ => StubMapsHandler.JsonResponse(
            HttpStatusCode.OK,
            """{"status":"NOT_FOUND"}""");

        var resp = await client.GetAsync("/api/kb/maps/places/missing-id");

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        Assert.Equal("MAP_PLACE_NOT_FOUND", doc.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Route_falls_back_to_osrm_and_second_request_uses_cache()
    {
        var client = await CreateAuthenticatedClientAsync();
        factory.GoongHandler.Respond = _ => StubMapsHandler.JsonResponse(HttpStatusCode.OK, """{"status":"ZERO_RESULTS","routes":[]}""");
        factory.OsrmHandler.Requests.Clear();
        factory.OsrmHandler.Respond = _ => StubMapsHandler.JsonResponse(
            HttpStatusCode.OK,
            """{"routes":[{"distance":1850,"duration":410,"geometry":"poly123"}]}""");

        var first = await client.GetAsync("/api/kb/maps/route?origin=21.0211,105.8411&destination=21.0311,105.8511&mode=car");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        using var doc1 = JsonDocument.Parse(await first.Content.ReadAsStringAsync());
        Assert.Equal("osm", doc1.RootElement.GetProperty("provider").GetString());
        Assert.Single(factory.OsrmHandler.Requests);

        var second = await client.GetAsync("/api/kb/maps/route?origin=21.0211,105.8411&destination=21.0311,105.8511&mode=car");
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Single(factory.OsrmHandler.Requests);
    }

    [Fact]
    public async Task Maps_rate_limit_returns_429_rate_limited()
    {
        using var limitedFactory = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("KB:Maps:RateLimitPerMinute", "5"));
        var client = limitedFactory.CreateClient();
        var auth = await client.PostAsync("/api/users/guest-sessions", null);
        auth.EnsureSuccessStatusCode();

        HttpResponseMessage? last = null;
        for (var i = 0; i < 6; i++)
        {
            last = await client.GetAsync("/api/kb/maps/autocomplete?input=hn");
        }

        Assert.NotNull(last);
        Assert.Equal(HttpStatusCode.TooManyRequests, last!.StatusCode);
        using var doc = JsonDocument.Parse(await last.Content.ReadAsStringAsync());
        Assert.Equal("RATE_LIMITED", doc.RootElement.GetProperty("code").GetString());
    }
}
