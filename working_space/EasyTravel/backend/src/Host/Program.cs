using Conversations.Api;
using Conversations.Application;
using Conversations.Infrastructure;
using Feedback;
using Host.Health;
using Host.Security;
using KB;
using KB.Infrastructure.Maps;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shared.AgentClient;
using Shared.Kernel.Security;
using Trips.Api;
using Trips.Application;
using Trips.Infrastructure;
using Users;
using Users.Contracts;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Missing configuration 'ConnectionStrings:Default'");
}

builder.Services.AddAgentClient(builder.Configuration);

builder.Services.AddProblemDetails();

builder.Services.AddTripsApplication();
builder.Services.AddTripsInfrastructure(builder.Configuration);
builder.Services.AddConversationsApplication();
builder.Services.AddConversationsInfrastructure(builder.Configuration);
builder.Services.AddUsersModule(builder.Configuration);
builder.Services.AddKBModule(builder.Configuration);
builder.Services.AddFeedbackModule(builder.Configuration);

builder.Services
    .AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, InternalTokenAuthenticationHandler>(
        InternalAccess.SchemeName,
        _ => { });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder(UsersAuthentication.SchemeName)
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(InternalAccess.PolicyName, policy =>
        policy.AddAuthenticationSchemes(InternalAccess.SchemeName)
            .RequireAuthenticatedUser());
});

builder.Services
    .AddHealthChecks()
    .AddNpgSql(
        connectionString,
        name: "database",
        failureStatus: HealthStatus.Unhealthy,
        timeout: TimeSpan.FromSeconds(3))
    .AddCheck<AgentHealthCheck>(
        "agent",
        failureStatus: HealthStatus.Degraded)
    .AddCheck<MapsHealthCheck>(
        "maps",
        failureStatus: HealthStatus.Degraded);

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/api/health", new HealthCheckOptions
{
    ResponseWriter = HealthResponseWriter.WriteAsync,
    ResultStatusCodes =
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status200OK,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable,
    },
}).AllowAnonymous();

app.MapTripsEndpoints();
app.MapConversationsEndpoints();
app.MapUsersEndpoints();
app.MapKBEndpoints();
app.MapFeedbackEndpoints();

app.Run();

public partial class Program;
