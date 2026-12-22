using KB.Domain.Places;

namespace KB.Application.Import;

public interface IKbTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}

public interface IKbStore
{
    Task<IReadOnlyList<Place>> GetAllPlacesAsync(CancellationToken ct);

    Task<IReadOnlyList<Narration>> GetAllNarrationsAsync(CancellationToken ct);

    void Add(Place place);

    void Add(Narration narration);

    Task<IKbTransaction> BeginTransactionAsync(CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}

public sealed record ImportReport(
    int Created,
    int Updated,
    int Deactivated,
    int Unchanged,
    int NarrationsCreated,
    int NarrationsUpdated,
    int NarrationsDeactivated,
    int NarrationsUnchanged);

public sealed record GeocodeReport(int Filled, int Skipped, int Failed, IReadOnlyList<string> Warnings);

public sealed record PlaceSummary(
    string Slug,
    PlaceCategory Category,
    string Area,
    bool HasOpeningHours,
    bool HasPrice,
    bool HasIndoor,
    bool IsVerified);

public sealed record NarrationSummary(string Slug, Guid PlaceId, bool IsVerified);

public sealed record CoverageCheck(string Name, string Required, string Actual, bool Passed);

public sealed record KbStats(
    int ActivePlaces,
    int ActiveNarrations,
    int VerifiedPlaces,
    int MissingOpeningHours,
    int MissingPrice,
    IReadOnlyDictionary<string, int> ByCategory,
    IReadOnlyDictionary<string, int> ByArea,
    IReadOnlyList<CoverageCheck> Checks)
{
    public bool MeetsAllThresholds => Checks.All(c => c.Passed);
}
