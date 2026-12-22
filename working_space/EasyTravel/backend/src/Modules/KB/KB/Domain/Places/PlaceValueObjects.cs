using Shared.Kernel;

namespace KB.Domain.Places;

public sealed record PriceRange(int MinVnd, int MaxVnd, string? Note)
{
    public const int MaxAllowedVnd = 50_000_000;

    public static Result<PriceRange> Create(int minVnd, int maxVnd, string? note = null)
    {
        if (minVnd < 0 || maxVnd < minVnd || maxVnd > MaxAllowedVnd)
        {
            return Result<PriceRange>.Failure(KbErrors.InvalidDataset);
        }

        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmedNote is { Length: > 200 })
        {
            return Result<PriceRange>.Failure(KbErrors.InvalidDataset);
        }

        return Result<PriceRange>.Success(new PriceRange(minVnd, maxVnd, trimmedNote));
    }
}

public sealed record SourceRef(string Url, string Title);

public enum VerificationStatus
{
    Unverified,
    Verified,
}

public sealed record Verification(
    VerificationStatus Status,
    DateOnly? VerifiedAt,
    string? VerifiedBy);

public enum LocationSource
{
    Manual,
    Goong,
    Osm,
}

public enum PlaceCategory
{
    HistoricSite,
    ReligiousSite,
    Museum,
    NaturePark,
    Food,
    Cafe,
    MarketShopping,
    Entertainment,
    Neighborhood,
}

public static class PlaceEnumMapping
{
    public static string ToSnakeCase(this PlaceCategory category) => category switch
    {
        PlaceCategory.HistoricSite => "historic_site",
        PlaceCategory.ReligiousSite => "religious_site",
        PlaceCategory.Museum => "museum",
        PlaceCategory.NaturePark => "nature_park",
        PlaceCategory.Food => "food",
        PlaceCategory.Cafe => "cafe",
        PlaceCategory.MarketShopping => "market_shopping",
        PlaceCategory.Entertainment => "entertainment",
        PlaceCategory.Neighborhood => "neighborhood",
        _ => "historic_site",
    };

    public static bool TryParseCategory(string? value, out PlaceCategory category)
    {
        switch (value?.Trim())
        {
            case "historic_site":
                category = PlaceCategory.HistoricSite;
                return true;
            case "religious_site":
                category = PlaceCategory.ReligiousSite;
                return true;
            case "museum":
                category = PlaceCategory.Museum;
                return true;
            case "nature_park":
                category = PlaceCategory.NaturePark;
                return true;
            case "food":
                category = PlaceCategory.Food;
                return true;
            case "cafe":
                category = PlaceCategory.Cafe;
                return true;
            case "market_shopping":
                category = PlaceCategory.MarketShopping;
                return true;
            case "entertainment":
                category = PlaceCategory.Entertainment;
                return true;
            case "neighborhood":
                category = PlaceCategory.Neighborhood;
                return true;
            default:
                category = PlaceCategory.HistoricSite;
                return false;
        }
    }

    public static string ToApiValue(this LocationSource source) => source switch
    {
        LocationSource.Manual => "manual",
        LocationSource.Goong => "goong",
        LocationSource.Osm => "osm",
        _ => "manual",
    };

    public static bool TryParseLocationSource(string? value, out LocationSource source)
    {
        switch (value?.Trim())
        {
            case "manual":
                source = LocationSource.Manual;
                return true;
            case "goong":
                source = LocationSource.Goong;
                return true;
            case "osm":
                source = LocationSource.Osm;
                return true;
            default:
                source = LocationSource.Manual;
                return false;
        }
    }

    public static string ToApiValue(this VerificationStatus status) =>
        status == VerificationStatus.Verified ? "verified" : "unverified";

    public static bool TryParseVerificationStatus(string? value, out VerificationStatus status)
    {
        switch (value?.Trim())
        {
            case "verified":
                status = VerificationStatus.Verified;
                return true;
            case "unverified":
                status = VerificationStatus.Unverified;
                return true;
            default:
                status = VerificationStatus.Unverified;
                return false;
        }
    }
}

public static class HanoiAreas
{
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        "Ba Đình",
        "Hoàn Kiếm",
        "Tây Hồ",
        "Long Biên",
        "Cầu Giấy",
        "Đống Đa",
        "Hai Bà Trưng",
        "Hoàng Mai",
        "Thanh Xuân",
        "Nam Từ Liêm",
        "Bắc Từ Liêm",
        "Hà Đông",
        "Sơn Tây",
        "Ba Vì",
        "Chương Mỹ",
        "Đan Phượng",
        "Đông Anh",
        "Gia Lâm",
        "Hoài Đức",
        "Mê Linh",
        "Mỹ Đức",
        "Phú Xuyên",
        "Phúc Thọ",
        "Quốc Oai",
        "Sóc Sơn",
        "Thạch Thất",
        "Thanh Oai",
        "Thanh Trì",
        "Thường Tín",
        "Ứng Hoà",
    };
}
