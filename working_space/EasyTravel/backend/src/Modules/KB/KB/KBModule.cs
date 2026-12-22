using System.Threading.RateLimiting;
using KB.Api;
using KB.Application.Import;
using KB.Application.Knowledge;
using KB.Application.Maps;
using KB.Infrastructure.Import;
using KB.Infrastructure.Knowledge;
using KB.Infrastructure.Maps;
using KB.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Shared.Kernel.Security;
using Users.Contracts;

namespace KB;

public static class KBModule
{
    public const string MapsRateLimitPolicy = "kb-maps";
    public const string MapsInternalRateLimitPolicy = "kb-maps-internal";
    public const string KnowledgeSearchRateLimitPolicy = "kb-search-internal";

    public static IServiceCollection AddKBModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        _ = configuration;

        services
            .AddOptions<MapsOptions>()
            .BindConfiguration(MapsOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IMapCache, MemoryMapCache>();
        services.AddSingleton<OsmRequestThrottle>();
        services.AddSingleton(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<MapsOptions>>().Value;
            var breaker = new GoongCircuitBreaker(sp.GetRequiredService<TimeProvider>());
            if (string.IsNullOrWhiteSpace(opts.GoongApiKey))
            {
                breaker.MarkMissingKey();
            }

            return breaker;
        });

        services
            .AddHttpClient<IPrimaryMapProvider, GoongMapProvider>(GoongMapProvider.HttpClientName, (sp, client) =>
            {
                var opts = sp.GetRequiredService<IOptions<MapsOptions>>().Value;
                client.BaseAddress = new Uri(opts.GoongBaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
            })
            .RemoveAllLoggers();

        services
            .AddHttpClient(OsmFallbackProvider.NominatimClientName, (sp, client) =>
            {
                var opts = sp.GetRequiredService<IOptions<MapsOptions>>().Value;
                client.BaseAddress = new Uri(opts.NominatimBaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
            })
            .RemoveAllLoggers();

        services
            .AddHttpClient(OsmFallbackProvider.OsrmClientName, (sp, client) =>
            {
                var opts = sp.GetRequiredService<IOptions<MapsOptions>>().Value;
                client.BaseAddress = new Uri(opts.OsrmBaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
            })
            .RemoveAllLoggers();

        services.AddSingleton<IFallbackMapProvider, OsmFallbackProvider>();
        services.AddSingleton<MapService>();

        services.AddSingleton<IKbDatasetSource, FileSystemKbDatasetSource>();
        services.AddSingleton<KbDatasetValidator>();
        services.AddScoped<GeocodeDatasetHandler>();

        services
            .AddOptions<EmbeddingOptions>()
            .BindConfiguration(EmbeddingOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddOptions<SearchOptions>()
            .BindConfiguration(SearchOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IQueryEmbeddingCache, QueryEmbeddingCache>();
        services
            .AddHttpClient<GeminiEmbeddingProvider>(GeminiEmbeddingProvider.HttpClientName, (sp, client) =>
            {
                var opts = sp.GetRequiredService<IOptions<EmbeddingOptions>>().Value;
                client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/");
                client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
            })
            .RemoveAllLoggers();

        services.AddSingleton<FakeEmbeddingProvider>();
        services.AddSingleton<IEmbeddingProvider>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<EmbeddingOptions>>().Value;
            return string.Equals(opts.Provider, "gemini", StringComparison.OrdinalIgnoreCase)
                ? sp.GetRequiredService<GeminiEmbeddingProvider>()
                : sp.GetRequiredService<FakeEmbeddingProvider>();
        });

        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<KbDbContext>(options =>
                options.UseNpgsql(
                    connectionString,
                    npgsql => npgsql.MigrationsHistoryTable(
                        KbDbContext.MigrationsHistoryTableName,
                        KbDbContext.SchemaName)));

            services.AddScoped<IKbStore, EfKbStore>();
            services.AddScoped<ImportKbDatasetHandler>();
            services.AddScoped<KbStatsQuery>();
            services.AddScoped<IKnowledgeSourceReader, EfKnowledgeSourceReader>();
            services.AddScoped<IKnowledgeStore, NpgsqlKnowledgeStore>();
            services.AddScoped<IndexKnowledgeHandler>();
            services.AddScoped<SearchKnowledgeHandler>();
        }

        services.AddRateLimiter(options =>
        {
            options.AddPolicy(MapsRateLimitPolicy, httpContext =>
            {
                var mapOptions = httpContext.RequestServices
                    .GetRequiredService<IOptions<MapsOptions>>()
                    .Value;
                var guestContext = httpContext.RequestServices.GetService<IGuestContext>();
                var partitionKey = guestContext?.GuestId?.ToString()
                    ?? httpContext.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown";

                return RateLimitPartition.GetSlidingWindowLimiter(
                    partitionKey,
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = mapOptions.RateLimitPerMinute,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 6,
                        QueueLimit = 0,
                    });
            });

            options.AddPolicy(MapsInternalRateLimitPolicy, httpContext =>
            {
                var mapOptions = httpContext.RequestServices
                    .GetRequiredService<IOptions<MapsOptions>>()
                    .Value;

                return RateLimitPartition.GetFixedWindowLimiter(
                    "global",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = mapOptions.InternalRateLimitPerMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    });
            });

            options.AddPolicy(KnowledgeSearchRateLimitPolicy, httpContext =>
            {
                var searchOptions = httpContext.RequestServices
                    .GetRequiredService<IOptions<SearchOptions>>()
                    .Value;

                return RateLimitPartition.GetFixedWindowLimiter(
                    "global",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = searchOptions.InternalRateLimitPerMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    });
            });
        });

        return services;
    }

    public static IEndpointRouteBuilder MapKBEndpoints(this IEndpointRouteBuilder app)
    {
        var mapsGroup = app
            .MapGroup("/api/kb/maps")
            .WithTags("KB Maps")
            .RequireRateLimiting(MapsRateLimitPolicy);
        mapsGroup.MapMapsEndpoints();

        var internalMapsGroup = app
            .MapGroup("/internal/kb/maps")
            .WithTags("KB Maps (Internal)")
            .RequireAuthorization(InternalAccess.PolicyName)
            .RequireRateLimiting(MapsInternalRateLimitPolicy);
        internalMapsGroup.MapInternalMapsEndpoints();

        var internalKnowledgeGroup = app
            .MapGroup("/internal/kb")
            .WithTags("KB Knowledge (Internal)")
            .RequireAuthorization(InternalAccess.PolicyName)
            .RequireRateLimiting(KnowledgeSearchRateLimitPolicy);
        internalKnowledgeGroup.MapKnowledgeEndpoints();

        return app;
    }

    public static async Task ApplyMigrationsAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<KbDbContext>();
        await dbContext.Database.MigrateAsync(ct);
    }
}
