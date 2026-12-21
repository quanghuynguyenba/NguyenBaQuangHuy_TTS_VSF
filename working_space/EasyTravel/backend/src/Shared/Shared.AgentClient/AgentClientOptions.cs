using System.ComponentModel.DataAnnotations;

namespace Shared.AgentClient;

public sealed class AgentClientOptions
{
    public const string SectionName = "Agent";

    [Required]
    public required Uri BaseUrl { get; init; }

    [Required]
    public required string InternalToken { get; init; }

    [Range(1, 60)]
    public int HealthTimeoutSeconds { get; init; } = 2;

    [Range(1, 30)]
    public int ConnectTimeoutSeconds { get; init; } = 3;

    [Range(1, 120)]
    public int FirstEventTimeoutSeconds { get; init; } = 20;

    [Range(1, 120)]
    public int IdleTimeoutSeconds { get; init; } = 30;

    [Range(0, 3)]
    public int MaxRetries { get; init; } = 1;
}
