using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Users.Application;
using Users.Contracts;

namespace Users.Api;

internal sealed partial class GuestSessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> schemeOptions,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    GuestSessionService guestSessionService,
    IOptions<GuestSessionOptions> guestSessionOptions,
    IHostEnvironment environment,
    IProblemDetailsService problemDetailsService)
    : AuthenticationHandler<AuthenticationSchemeOptions>(schemeOptions, loggerFactory, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = Request.Cookies[GuestSessionCookie.Name];
        if (string.IsNullOrEmpty(token))
        {
            return AuthenticateResult.NoResult();
        }

        var result = await guestSessionService.AuthenticateAsync(token, Context.RequestAborted);
        if (result is null)
        {
            return AuthenticateResult.NoResult();
        }

        if (result.Renewed)
        {
            GuestSessionCookie.Append(Response, token, environment, guestSessionOptions.Value.Lifetime);
            LogSessionRenewed(Logger, result.Session.Id);
        }

        var claims = new[]
        {
            new Claim(UsersAuthentication.GuestIdClaimType, result.Session.Id.ToString()),
        };
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return AuthenticateResult.Success(ticket);
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = Context,
            ProblemDetails =
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Guest session required",
                Extensions = { ["code"] = "GUEST_SESSION_REQUIRED" },
            },
        });
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Guest session renewed guest_id={GuestId}")]
    private static partial void LogSessionRenewed(ILogger logger, Guid guestId);
}
