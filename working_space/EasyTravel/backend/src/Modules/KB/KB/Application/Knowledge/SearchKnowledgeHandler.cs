using System.Diagnostics;
using KB.Domain;
using KB.Domain.Knowledge;
using KB.Domain.Places;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Kernel;

namespace KB.Application.Knowledge;

public sealed partial class SearchKnowledgeHandler(
    IKnowledgeSourceReader sourceReader,
    IKnowledgeStore store,
    IEmbeddingProvider embeddingProvider,
    IQueryEmbeddingCache queryCache,
    IOptions<SearchOptions> options,
    ILogger<SearchKnowledgeHandler> logger)
{
    public const int MaxQueryLength = 500;
    public const int MinTopK = 1;
    public const int MaxTopK = 10;
    public const int MaxChunksPerPlace = 2;
    public const double NameMatchBoost = 0.2;

    private readonly SearchOptions _options = options.Value;

    public async Task<Result<IReadOnlyList<KnowledgeResult>>> HandleAsync(
        string? query,
        int topK,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Trim().Length > MaxQueryLength || topK is < MinTopK or > MaxTopK)
        {
            return Result<IReadOnlyList<KnowledgeResult>>.Failure(KbErrors.InvalidInput);
        }

        var sw = Stopwatch.StartNew();
        var trimmed = query.Trim();
        var normalized = NameMatcher.Normalize(trimmed);

        EmbeddingVector queryVector;
        if (queryCache.TryGet(normalized, embeddingProvider.Model, out var cached) && cached is not null)
        {
            queryVector = cached;
        }
        else
        {
            try
            {
                queryVector = await embeddingProvider.EmbedQueryAsync(trimmed, ct);
                queryCache.Set(normalized, embeddingProvider.Model, queryVector);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (EmbeddingProviderException)
            {
                LogSearch(logger, topK, 0, sw.ElapsedMilliseconds, "embedding_error");
                return Result<IReadOnlyList<KnowledgeResult>>.Failure(KbErrors.KbSearchUnavailable);
            }
        }

        var active = await sourceReader.GetActiveAsync(ct);
        var placesById = active.Places.ToDictionary(p => p.Id);
        var narrationsByPlace = active.Narrations
            .GroupBy(n => n.PlaceId)
            .ToDictionary(g => g.Key, g => g.First());

        var vectorHits = await store.SearchAsync(queryVector, embeddingProvider.Model, topK * 3, ct);
        var nameMatchedIds = NameMatcher.FindPlaceIds(
            trimmed,
            active.Places.Select(p => (p.Id, p.Name, (IReadOnlyList<string>)p.Aliases)));

        var merged = new Dictionary<Guid, ChunkHit>();
        foreach (var hit in vectorHits)
        {
            merged[hit.ChunkId] = hit;
        }

        if (nameMatchedIds.Count > 0)
        {
            var matchedChunks = await store.GetChunksForPlacesAsync(nameMatchedIds, queryVector, embeddingProvider.Model, ct);
            foreach (var hit in matchedChunks)
            {
                merged[hit.ChunkId] = hit;
            }
        }

        var matchedSet = nameMatchedIds.ToHashSet();
        var scored = merged.Values
            .Where(h => placesById.ContainsKey(h.PlaceId))
            .Select(h => matchedSet.Contains(h.PlaceId)
                ? h with { Score = Math.Min(1.0, h.Score + NameMatchBoost) }
                : h)
            .Where(h => h.Score >= _options.MinScore)
            .OrderByDescending(h => h.Score)
            .ToArray();

        var selected = new List<KnowledgeResult>(topK);
        var perPlaceCount = new Dictionary<Guid, int>();

        foreach (var hit in scored)
        {
            var count = perPlaceCount.GetValueOrDefault(hit.PlaceId);
            if (count >= MaxChunksPerPlace)
            {
                continue;
            }

            var place = placesById[hit.PlaceId];
            string? title = null;
            var sources = place.Sources.Select(s => s.Url).Take(2).ToArray();
            var verification = place.Verification;
            var updatedAt = place.UpdatedAt;

            if (hit.SourceType == ChunkSourceType.Narration && narrationsByPlace.TryGetValue(hit.PlaceId, out var narration))
            {
                title = narration.Title;
                sources = narration.Sources.Select(s => s.Url).Take(2).ToArray();
                verification = narration.Verification;
                updatedAt = narration.UpdatedAt;
            }

            selected.Add(new KnowledgeResult(
                place.Slug,
                place.Name,
                place.Category.ToSnakeCase(),
                place.Area,
                hit.SourceType.ToApiValue(),
                title,
                hit.Content,
                Math.Round(hit.Score, 4),
                verification.Status.ToApiValue(),
                verification.VerifiedAt,
                updatedAt,
                sources));

            perPlaceCount[hit.PlaceId] = count + 1;
            if (selected.Count >= topK)
            {
                break;
            }
        }

        LogSearch(logger, topK, selected.Count, sw.ElapsedMilliseconds, "ok");
        return Result<IReadOnlyList<KnowledgeResult>>.Success(selected);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "kb search topK={TopK} hits={Hits} durationMs={DurationMs} outcome={Outcome}")]
    private static partial void LogSearch(
        ILogger logger,
        int topK,
        int hits,
        long durationMs,
        string outcome);
}
