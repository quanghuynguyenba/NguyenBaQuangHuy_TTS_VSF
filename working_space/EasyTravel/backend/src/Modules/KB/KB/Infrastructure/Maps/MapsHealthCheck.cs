using KB.Application.Maps;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KB.Infrastructure.Maps;

public sealed class MapsHealthCheck(GoongCircuitBreaker breaker) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (breaker.IsOpen)
        {
            var reason = breaker.OpenReason ?? "open";
            return Task.FromResult(HealthCheckResult.Degraded(
                $"Goong maps circuit breaker is open ({reason}).",
                data: new Dictionary<string, object> { ["reason"] = reason }));
        }

        return Task.FromResult(HealthCheckResult.Healthy("Goong maps provider is ready."));
    }
}
