using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Host.Health;

public sealed partial class AgentHealthCheck(
    IHttpClientFactory httpClientFactory,
    ILogger<AgentHealthCheck> logger) : IHealthCheck
{
    public const string HttpClientName = "agent";

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return HealthCheckResult.Healthy();
            }

            LogNonSuccessStatus(logger, (int)response.StatusCode);
            return new HealthCheckResult(context.Registration.FailureStatus);
        }
        catch (Exception ex)
        {
            LogHealthCheckFailed(logger, ex.GetType().Name);
            return new HealthCheckResult(context.Registration.FailureStatus);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Agent health check returned HTTP {StatusCode}.")]
    private static partial void LogNonSuccessStatus(ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Agent health check failed with {ExceptionType}.")]
    private static partial void LogHealthCheckFailed(ILogger logger, string exceptionType);
}
