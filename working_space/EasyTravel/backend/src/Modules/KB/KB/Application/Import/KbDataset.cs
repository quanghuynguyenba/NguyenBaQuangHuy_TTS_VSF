namespace KB.Application.Import;

public sealed record LocationDto(double Lat, double Lng);

public sealed record PriceDto(int MinVnd, int MaxVnd, string? Note);

public sealed record SourceRefDto(string Url, string Title);

public sealed record VerificationDto(string Status, string? VerifiedAt, string? VerifiedBy);

public sealed record PlaceDto(
    string Slug,
    string Name,
    IReadOnlyList<string>? Aliases,
    string Category,
    string Area,
    string? Ward,
    string Address,
    LocationDto? Location,
    string? LocationSource,
    Dictionary<string, IReadOnlyList<string>>? OpeningHours,
    string? OpeningHoursNote,
    PriceDto? Price,
    int? TypicalVisitMinutes,
    bool? Indoor,
    string Description,
    IReadOnlyList<string>? Tags,
    IReadOnlyList<SourceRefDto>? Sources,
    VerificationDto? Verification);

public sealed record NarrationDto(
    string Slug,
    string PlaceSlug,
    string Title,
    string ContentFile,
    IReadOnlyList<SourceRefDto>? Sources,
    VerificationDto? Verification);

public sealed record ValidationIssue(string Path, string Message);

public enum ValidationMode
{
    Validate,
    Import,
}

public sealed record KbDataset(
    IReadOnlyList<PlaceDto> Places,
    IReadOnlyList<NarrationDto> Narrations,
    IReadOnlyDictionary<string, string> NarrationContents,
    IReadOnlyList<ValidationIssue> ReadIssues);

public interface IKbDatasetSource
{
    Task<KbDataset> ReadAsync(string directory, CancellationToken ct);

    Task WritePlacesAsync(string directory, IReadOnlyList<PlaceDto> places, CancellationToken ct);
}
