using System.ComponentModel.DataAnnotations;

namespace Users.Application;

public sealed class GuestSessionOptions
{
    public const string SectionName = "Users:GuestSession";

    [Range(1, 365)]
    public int LifetimeDays { get; init; } = 30;

    [Range(1, 1000)]
    public int CreatePermitPerMinute { get; init; } = 10;

    public TimeSpan Lifetime => TimeSpan.FromDays(LifetimeDays);
}
