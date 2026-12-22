using System.Text.RegularExpressions;
using Shared.Kernel;

namespace KB.Domain.Places;

public sealed record PlaceData(
    string Slug,
    string Name,
    IReadOnlyList<string> Aliases,
    PlaceCategory Category,
    string Area,
    string? Ward,
    string Address,
    double Lat,
    double Lng,
    LocationSource LocationSource,
    OpeningHours OpeningHours,
    string? OpeningHoursNote,
    PriceRange? Price,
    int? TypicalVisitMinutes,
    bool? Indoor,
    string Description,
    IReadOnlyList<string> Tags,
    IReadOnlyList<SourceRef> Sources,
    Verification Verification);

public sealed partial class Place
{
    public const double MinHanoiLat = 20.53;
    public const double MaxHanoiLat = 21.39;
    public const double MinHanoiLng = 105.28;
    public const double MaxHanoiLng = 106.03;

    private Place()
    {
        Slug = string.Empty;
        Name = string.Empty;
        Aliases = [];
        Area = string.Empty;
        Address = string.Empty;
        OpeningHours = OpeningHours.Unknown;
        Description = string.Empty;
        Tags = [];
        Sources = [];
        Verification = new Verification(VerificationStatus.Unverified, null, null);
        ContentHash = string.Empty;
    }

    public Guid Id { get; private set; }
    public string Slug { get; private set; }
    public string Name { get; private set; }
    public string[] Aliases { get; private set; }
    public PlaceCategory Category { get; private set; }
    public string Area { get; private set; }
    public string? Ward { get; private set; }
    public string Address { get; private set; }
    public double Lat { get; private set; }
    public double Lng { get; private set; }
    public LocationSource LocationSource { get; private set; }
    public OpeningHours OpeningHours { get; private set; }
    public string? OpeningHoursNote { get; private set; }
    public PriceRange? Price { get; private set; }
    public short? TypicalVisitMinutes { get; private set; }
    public bool? Indoor { get; private set; }
    public string Description { get; private set; }
    public string[] Tags { get; private set; }
    public SourceRef[] Sources { get; private set; }
    public Verification Verification { get; private set; }
    public bool IsActive { get; private set; }
    public string ContentHash { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static bool IsInHanoiBbox(double lat, double lng) =>
        !double.IsNaN(lat)
        && !double.IsInfinity(lat)
        && !double.IsNaN(lng)
        && !double.IsInfinity(lng)
        && lat is >= MinHanoiLat and <= MaxHanoiLat
        && lng is >= MinHanoiLng and <= MaxHanoiLng;

    public static bool IsValidSlug(string? slug) =>
        !string.IsNullOrEmpty(slug) && slug.Length <= 100 && SlugRegex().IsMatch(slug);

    public static Result<Place> Create(PlaceData data, DateTimeOffset now)
    {
        var validation = Validate(data, DateOnly.FromDateTime(now.UtcDateTime));
        if (!validation.IsSuccess)
        {
            return Result<Place>.Failure(validation.Error);
        }

        var place = new Place
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
        place.Assign(data);
        place.ContentHash = ComputeHash(data);
        return Result<Place>.Success(place);
    }

    public Result<bool> ApplyUpdate(PlaceData data, DateTimeOffset now)
    {
        var validation = Validate(data, DateOnly.FromDateTime(now.UtcDateTime));
        if (!validation.IsSuccess)
        {
            return Result<bool>.Failure(validation.Error);
        }

        var newHash = ComputeHash(data);
        if (IsActive && string.Equals(ContentHash, newHash, StringComparison.Ordinal))
        {
            return Result<bool>.Success(false);
        }

        Assign(data);
        ContentHash = newHash;
        IsActive = true;
        UpdatedAt = now;
        return Result<bool>.Success(true);
    }

    public void Deactivate(DateTimeOffset now)
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;
        UpdatedAt = now;
    }

    private void Assign(PlaceData data)
    {
        Slug = data.Slug;
        Name = data.Name.Trim();
        Aliases = data.Aliases.Select(a => a.Trim()).ToArray();
        Category = data.Category;
        Area = data.Area.Trim();
        Ward = string.IsNullOrWhiteSpace(data.Ward) ? null : data.Ward.Trim();
        Address = data.Address.Trim();
        Lat = data.Lat;
        Lng = data.Lng;
        LocationSource = data.LocationSource;
        OpeningHours = data.OpeningHours;
        OpeningHoursNote = string.IsNullOrWhiteSpace(data.OpeningHoursNote) ? null : data.OpeningHoursNote.Trim();
        Price = data.Price;
        TypicalVisitMinutes = data.TypicalVisitMinutes.HasValue ? (short)data.TypicalVisitMinutes.Value : null;
        Indoor = data.Indoor;
        Description = data.Description.Trim();
        Tags = data.Tags.Select(t => t.Trim()).ToArray();
        Sources = data.Sources.Select(s => new SourceRef(s.Url.Trim(), s.Title.Trim())).ToArray();
        Verification = data.Verification;
    }

    private static Result<bool> Validate(PlaceData data, DateOnly today)
    {
        if (!IsValidSlug(data.Slug))
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        if (string.IsNullOrWhiteSpace(data.Name) || data.Name.Trim().Length is < 2 or > 200)
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        if (!HanoiAreas.All.Contains(data.Area))
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        if (data.Ward is { Length: > 100 })
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        if (string.IsNullOrWhiteSpace(data.Address) || data.Address.Trim().Length is < 5 or > 300)
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        if (!IsInHanoiBbox(data.Lat, data.Lng))
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        if (data.OpeningHoursNote is { Length: > 300 })
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        if (data.TypicalVisitMinutes is < 10 or > 480)
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        if (string.IsNullOrWhiteSpace(data.Description) || data.Description.Trim().Length is < 20 or > 2000)
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        if (data.Tags.Count > 15 || data.Tags.Any(t => string.IsNullOrWhiteSpace(t) || t.Trim().Length > 40))
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        if (data.Sources.Count is < 1 or > 10 || data.Sources.Any(s => !IsValidHttpsUrl(s.Url) || string.IsNullOrWhiteSpace(s.Title) || s.Title.Length > 200))
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        if (!IsValidVerification(data.Verification, today))
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        return Result<bool>.Success(true);
    }

    internal static bool IsValidHttpsUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);

    internal static bool IsValidVerification(Verification verification, DateOnly today)
    {
        if (verification.Status == VerificationStatus.Verified)
        {
            return verification.VerifiedAt is not null
                && verification.VerifiedAt.Value <= today
                && !string.IsNullOrWhiteSpace(verification.VerifiedBy)
                && verification.VerifiedBy.Length <= 100;
        }

        return true;
    }

    private static string ComputeHash(PlaceData data)
    {
        var hoursObj = data.OpeningHours.IsKnown
            ? data.OpeningHours.Week
                .OrderBy(kv => kv.Key)
                .ToDictionary(
                    kv => kv.Key.ToString(),
                    kv => kv.Value.Select(r => r.ToString()).ToArray())
            : null;

        return Places.ContentHash.Compute(new
        {
            address = data.Address.Trim(),
            aliases = data.Aliases.Select(a => a.Trim()).ToArray(),
            area = data.Area.Trim(),
            category = data.Category.ToSnakeCase(),
            description = data.Description.Trim(),
            indoor = data.Indoor,
            lat = Math.Round(data.Lat, 6),
            lng = Math.Round(data.Lng, 6),
            locationSource = data.LocationSource.ToApiValue(),
            name = data.Name.Trim(),
            openingHours = hoursObj,
            openingHoursNote = string.IsNullOrWhiteSpace(data.OpeningHoursNote) ? null : data.OpeningHoursNote.Trim(),
            price = data.Price,
            slug = data.Slug,
            sources = data.Sources.Select(s => new { title = s.Title.Trim(), url = s.Url.Trim() }).ToArray(),
            tags = data.Tags.Select(t => t.Trim()).ToArray(),
            typicalVisitMinutes = data.TypicalVisitMinutes,
            verification = new
            {
                status = data.Verification.Status.ToApiValue(),
                verifiedAt = data.Verification.VerifiedAt?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                verifiedBy = data.Verification.VerifiedBy?.Trim(),
            },
            ward = string.IsNullOrWhiteSpace(data.Ward) ? null : data.Ward.Trim(),
        });
    }

    [GeneratedRegex(@"^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugRegex();
}
