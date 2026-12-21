using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace Host.Tests;

public sealed class HealthEndpointTests(EasyTravelApiFactory factory)
    : IClassFixture<EasyTravelApiFactory>
{
    [Fact]
    public async Task Returns_200_Healthy_when_db_and_agent_ok()
    {
        factory.AgentHandler.Responder =
            _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));

        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal("Healthy", doc.RootElement.GetProperty("checks").GetProperty("database").GetString());
        Assert.Equal("Healthy", doc.RootElement.GetProperty("checks").GetProperty("agent").GetString());
        Assert.True(doc.RootElement.TryGetProperty("durationMs", out _));
    }

    [Fact]
    public async Task Returns_200_Degraded_when_agent_returns_500()
    {
        factory.AgentHandler.Responder =
            _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));

        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Degraded", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal("Healthy", doc.RootElement.GetProperty("checks").GetProperty("database").GetString());
        Assert.Equal("Unhealthy", doc.RootElement.GetProperty("checks").GetProperty("agent").GetString());
    }

    [Fact]
    public async Task Returns_200_Degraded_when_agent_times_out()
    {
        factory.AgentHandler.Responder = async ct =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        };

        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Degraded", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal("Unhealthy", doc.RootElement.GetProperty("checks").GetProperty("agent").GetString());
        Assert.True(
            doc.RootElement.GetProperty("durationMs").GetInt64() < 4000,
            "Agent timeout health check must not hang beyond configured timeout.");
    }

    [Fact]
    public async Task Returns_503_Unhealthy_when_db_unreachable()
    {
        using var unreachableFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting(
                "ConnectionStrings:Default",
                "Host=127.0.0.1;Port=1;Database=easytravel;Username=easytravel;Password=secret;Timeout=1");
        });

        factory.AgentHandler.Responder =
            _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));

        using var client = unreachableFactory.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Unhealthy", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal("Unhealthy", doc.RootElement.GetProperty("checks").GetProperty("database").GetString());
    }

    [Fact]
    public async Task Response_body_does_not_leak_exception_details()
    {
        factory.AgentHandler.Responder =
            _ => throw new InvalidOperationException("SUPER_SECRET_INTERNAL_ERROR");

        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative));
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("SUPER_SECRET_INTERNAL_ERROR", body, StringComparison.Ordinal);
        Assert.DoesNotContain("InvalidOperationException", body, StringComparison.Ordinal);
        Assert.DoesNotContain("agent.test", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Fails_fast_when_agent_base_url_missing()
    {
        using var invalidFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Agent:BaseUrl", string.Empty);
        });

        Assert.Throws<OptionsValidationException>(() => invalidFactory.CreateClient());
    }

    [Fact]
    public void Fails_fast_when_agent_internal_token_missing()
    {
        using var invalidFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Agent:InternalToken", string.Empty);
        });

        Assert.Throws<OptionsValidationException>(() => invalidFactory.CreateClient());
    }
}
