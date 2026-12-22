using KB.Domain.Places;

namespace KB.Application.Import;

public sealed class KbStatsQuery(IKbStore store)
{
    public async Task<KbStats> HandleAsync(CancellationToken ct)
    {
        var activePlaces = (await store.GetAllPlacesAsync(ct))
            .Where(p => p.IsActive)
            .ToArray();
        var activeNarrations = (await store.GetAllNarrationsAsync(ct))
            .Where(n => n.IsActive)
            .ToArray();

        var placeSummaries = activePlaces
            .Select(p => new PlaceSummary(
                p.Slug,
                p.Category,
                p.Area,
                p.OpeningHours?.IsKnown == true,
                p.Price is not null,
                p.Indoor is not null,
                p.Verification.Status == VerificationStatus.Verified))
            .ToArray();

        var narrationSummaries = activeNarrations
            .Select(n => new NarrationSummary(
                n.Slug,
                n.PlaceId,
                n.Verification.Status == VerificationStatus.Verified))
            .ToArray();

        var byCategory = activePlaces
            .GroupBy(p => p.Category.ToSnakeCase(), StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

        var byArea = activePlaces
            .GroupBy(p => p.Area, StringComparer.Ordinal)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

        var checks = CoverageRules.Evaluate(placeSummaries, narrationSummaries);

        return new KbStats(
            activePlaces.Length,
            activeNarrations.Length,
            placeSummaries.Count(p => p.IsVerified),
            placeSummaries.Count(p => !p.HasOpeningHours),
            placeSummaries.Count(p => !p.HasPrice),
            byCategory,
            byArea,
            checks);
    }
}
