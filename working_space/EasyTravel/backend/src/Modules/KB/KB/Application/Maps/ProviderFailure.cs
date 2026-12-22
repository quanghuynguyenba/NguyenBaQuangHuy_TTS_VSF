using System.Globalization;

namespace KB.Application.Maps;

public enum ProviderFailureKind
{
    Auth,
    Quota,
    RateLimited,
    Transient,
    NotFound,
    BadRequest,
}

public sealed class ProviderException(ProviderFailureKind kind, int? statusCode = null)
    : Exception($"Map provider failed with kind '{kind}' (status {statusCode?.ToString(CultureInfo.InvariantCulture) ?? "none"}).")
{
    public ProviderFailureKind Kind { get; } = kind;
    public int? StatusCode { get; } = statusCode;
}
