using Host.Health;
using KB.Infrastructure.Maps;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Testcontainers.PostgreSql;
using Xunit;

namespace Host.Tests;

public sealed class EasyTravelApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg16")
        .WithDatabase("easytravel")
        .WithUsername("easytravel")
        .WithPassword("test-password")
        .Build();

    public StubAgentHandler AgentHandler { get; } = new();
    public StubMapsHandler GoongHandler { get; } = new();
    public StubMapsHandler NominatimHandler { get; } = new();
    public StubMapsHandler OsrmHandler { get; } = new();

    public string? ConnectionStringOverride { get; set; }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", ConnectionStringOverride ?? _postgres.GetConnectionString());
        builder.UseSetting("Agent:BaseUrl", "http://agent.test");
        builder.UseSetting("Agent:InternalToken", "test-internal-token");
        builder.UseSetting("Agent:HealthTimeoutSeconds", "1");
        builder.UseSetting("Users:GuestSession:CreatePermitPerMinute", "1000");
        builder.UseSetting("KB:Maps:GoongApiKey", "test-key");
        builder.UseSetting("KB:Maps:ContactEmail", "test@example.com");
        builder.UseSetting("KB:Maps:RateLimitPerMinute", "30");
        builder.UseSetting("KB:Maps:InternalRateLimitPerMinute", "120");
        builder.UseSetting("KB:Embedding:Provider", "fake");
        builder.UseSetting("KB:Search:MinScore", "0.5");

        builder.ConfigureServices(services =>
        {
            services.Configure<HttpClientFactoryOptions>(AgentHealthCheck.HttpClientName, options =>
            {
                options.HttpMessageHandlerBuilderActions.Add(httpBuilder =>
                {
                    httpBuilder.PrimaryHandler = AgentHandler;
                });
            });

            services.Configure<HttpClientFactoryOptions>(GoongMapProvider.HttpClientName, options =>
            {
                options.HttpMessageHandlerBuilderActions.Add(httpBuilder =>
                {
                    httpBuilder.PrimaryHandler = GoongHandler;
                });
            });

            services.Configure<HttpClientFactoryOptions>(OsmFallbackProvider.NominatimClientName, options =>
            {
                options.HttpMessageHandlerBuilderActions.Add(httpBuilder =>
                {
                    httpBuilder.PrimaryHandler = NominatimHandler;
                });
            });

            services.Configure<HttpClientFactoryOptions>(OsmFallbackProvider.OsrmClientName, options =>
            {
                options.HttpMessageHandlerBuilderActions.Add(httpBuilder =>
                {
                    httpBuilder.PrimaryHandler = OsrmHandler;
                });
            });
        });
    }
}
