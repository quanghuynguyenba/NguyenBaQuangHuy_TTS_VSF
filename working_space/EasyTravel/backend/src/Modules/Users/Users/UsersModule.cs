using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Users.Api;
using Users.Application;
using Users.Contracts;
using Users.Infrastructure.Persistence;

namespace Users;

public static class UsersModule
{
    public const string CreateGuestSessionRateLimitPolicy = "users-guest-session-create";

    public static IServiceCollection AddUsersModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Missing configuration 'ConnectionStrings:Default'");
        }

        services
            .AddOptions<GuestSessionOptions>()
            .BindConfiguration(GuestSessionOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContext<UsersDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable(
                    UsersDbContext.MigrationsHistoryTableName,
                    UsersDbContext.SchemaName)));

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IGuestSessionStore, EfGuestSessionStore>();
        services.AddScoped<GuestSessionService>();
        services.AddHttpContextAccessor();
        services.AddScoped<IGuestContext, HttpGuestContext>();

        services
            .AddAuthentication(UsersAuthentication.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, GuestSessionAuthenticationHandler>(
                UsersAuthentication.SchemeName,
                _ => { });

        services.AddRateLimiter(options =>
        {
            options.AddPolicy(CreateGuestSessionRateLimitPolicy, httpContext =>
            {
                var guestOptions = httpContext.RequestServices
                    .GetRequiredService<IOptions<GuestSessionOptions>>()
                    .Value;
                var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = guestOptions.CreatePermitPerMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    });
            });

            options.OnRejected = async (context, _) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                var problemDetailsService = context.HttpContext.RequestServices
                    .GetRequiredService<IProblemDetailsService>();

                await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too many requests",
                        Extensions = { ["code"] = "RATE_LIMITED" },
                    },
                });
            };
        });

        return services;
    }

    public static IEndpointRouteBuilder MapUsersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users").WithTags("Users");
        group.MapGuestSessionEndpoints();
        return app;
    }

    public static async Task ApplyMigrationsAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        await dbContext.Database.MigrateAsync(ct);
    }
}
