using System.ComponentModel.DataAnnotations;
using KB.Domain.Maps;

namespace KB.Application.Maps;

public sealed class MapsOptions : IValidatableObject
{
    public const string SectionName = "KB:Maps";

    public static readonly GeoPoint HanoiBias = new(21.0285, 105.8542);
    public const int HanoiRadiusKm = 50;

    public string? GoongApiKey { get; set; }

    [Required]
    [Url]
    public string GoongBaseUrl { get; set; } = "https://rsapi.goong.io";

    [Required]
    [Url]
    public string NominatimBaseUrl { get; set; } = "https://nominatim.openstreetmap.org";

    [Required]
    [Url]
    public string OsrmBaseUrl { get; set; } = "https://router.project-osrm.org";

    public bool FallbackEnabled { get; set; } = true;

    public string? ContactEmail { get; set; }

    [Range(1, 15)]
    public int TimeoutSeconds { get; set; } = 5;

    [Range(5, 300)]
    public int RateLimitPerMinute { get; set; } = 30;

    [Range(10, 1000)]
    public int InternalRateLimitPerMinute { get; set; } = 120;

    [Range(100, 100_000)]
    public int CacheSizeLimit { get; set; } = 10_000;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FallbackEnabled && string.IsNullOrWhiteSpace(ContactEmail))
        {
            yield return new ValidationResult(
                "ContactEmail is required when FallbackEnabled is true (Nominatim User-Agent policy).",
                [nameof(ContactEmail)]);
        }
    }
}
