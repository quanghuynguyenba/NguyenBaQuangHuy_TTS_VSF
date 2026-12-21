using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Users.Application;
using Users.Contracts;

namespace Users.Api;

internal sealed record GuestSessionResponse(Guid GuestId, DateTimeOffset ExpiresAt);

internal sealed record CurrentUserResponse(string Kind, Guid GuestId, DateTimeOffset ExpiresAt);

internal static partial class GuestSessionEndpoints
{
    public static IEndpointRouteBuilder MapGuestSessionEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/guest-sessions", EnsureGuestSessionAsync)
            .AllowAnonymous()
            .RequireRateLimiting(UsersModule.CreateGuestSessionRateLimitPolicy);

        group.MapGet("/me", GetMeAsync);

        return group;
    }

    private static async Task<IResult> EnsureGuestSessionAsync(
        HttpContext httpContext,
        GuestSessionService service,
        IOptions<GuestSessionOptions> options,
        IHostEnvironment environment,
        ILoggerFactory loggerFactory,
        CancellationToken ct)
    {
        var existingToken = httpContext.Request.Cookies[GuestSessionCookie.Name];
        var issue = await service.EnsureAsync(existingToken, ct);
        var payload = new GuestSessionResponse(issue.Session.Id, issue.Session.ExpiresAt);

        if (issue.Created && issue.NewToken is not null)
        {
            GuestSessionCookie.Append(httpContext.Response, issue.NewToken, environment, options.Value.Lifetime);
            var logger = loggerFactory.CreateLogger(typeof(GuestSessionEndpoints));
            if (logger.IsEnabled(LogLevel.Information))
            {
                LogSessionCreated(logger, issue.Session.Id);
            }

            return Results.Created("/api/users/me", payload);
        }

        return Results.Ok(payload);
    }

    private static async Task<IResult> GetMeAsync(
        HttpContext httpContext,
        IGuestContext guestContext,
        GuestSessionService service,
        CancellationToken ct)
    {
        if (guestContext.GuestId is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Guest session required",
                extensions: new Dictionary<string, object?> { ["code"] = "GUEST_SESSION_REQUIRED" });
        }

        var token = httpContext.Request.Cookies[GuestSessionCookie.Name];
        var auth = await service.AuthenticateAsync(token, ct);
        if (auth is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Guest session required",
                extensions: new Dictionary<string, object?> { ["code"] = "GUEST_SESSION_REQUIRED" });
        }

        return Results.Ok(new CurrentUserResponse("guest", auth.Session.Id, auth.Session.ExpiresAt));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Guest session created guest_id={GuestId}")]
    private static partial void LogSessionCreated(ILogger logger, Guid guestId);
}
