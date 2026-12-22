using KB.Domain;
using KB.Domain.Knowledge;
using Shared.Kernel;

namespace KB.Application.Knowledge;

public sealed class IndexKnowledgeHandler(
    IKnowledgeSourceReader sourceReader,
    IKnowledgeStore store,
    IEmbeddingProvider embeddingProvider,
    TimeProvider? timeProvider = null)
{
    public const int BatchSize = 50;
    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(4),
        TimeSpan.FromSeconds(8),
    ];

    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    public async Task<Result<IndexReport>> HandleAsync(CancellationToken ct)
    {
        var active = await sourceReader.GetActiveAsync(ct);
        var placesById = active.Places.ToDictionary(p => p.Id);

        var drafts = new List<KnowledgeChunkDraft>(active.Places.Count + active.Narrations.Count);
        foreach (var place in active.Places)
        {
            drafts.Add(ChunkBuilder.ForPlace(place));
        }

        foreach (var narration in active.Narrations)
        {
            if (placesById.TryGetValue(narration.PlaceId, out var place))
            {
                drafts.Add(ChunkBuilder.ForNarration(narration, place));
            }
        }

        var existing = (await store.GetChunkInfosAsync(ct))
            .ToDictionary(c => (c.SourceType, c.SourceId));

        var draftKeys = drafts.Select(d => (d.SourceType, d.SourceId)).ToHashSet();
        var toDelete = existing.Keys.Where(k => !draftKeys.Contains(k)).ToArray();

        var toEmbed = new List<KnowledgeChunkDraft>();
        var unchanged = 0;

        foreach (var draft in drafts)
        {
            if (existing.TryGetValue((draft.SourceType, draft.SourceId), out var info)
                && string.Equals(info.ContentHash, draft.ContentHash, StringComparison.Ordinal)
                && string.Equals(info.EmbeddingModel, embeddingProvider.Model, StringComparison.Ordinal))
            {
                unchanged++;
            }
            else
            {
                toEmbed.Add(draft);
            }
        }

        var embedded = 0;
        for (var offset = 0; offset < toEmbed.Count; offset += BatchSize)
        {
            var batch = toEmbed.Skip(offset).Take(BatchSize).ToArray();
            var texts = batch.Select(d => d.Content).ToArray();

            IReadOnlyList<EmbeddingVector>? vectors = null;
            for (var attempt = 0; attempt <= RetryDelays.Length; attempt++)
            {
                try
                {
                    vectors = await embeddingProvider.EmbedDocumentsAsync(texts, ct);
                    break;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (EmbeddingProviderException ex) when (ex.IsTransient && attempt < RetryDelays.Length)
                {
                    await Task.Delay(RetryDelays[attempt], _time, ct);
                }
                catch (EmbeddingProviderException)
                {
                    return Result<IndexReport>.Failure(KbErrors.EmbeddingFailed);
                }
            }

            if (vectors is null || vectors.Count != batch.Length)
            {
                return Result<IndexReport>.Failure(KbErrors.EmbeddingFailed);
            }

            var pairs = batch.Zip(vectors, (d, v) => (d, v)).ToArray();
            await store.UpsertAsync(pairs, embeddingProvider.Model, ct);
            embedded += pairs.Length;
        }

        if (toDelete.Length > 0)
        {
            await store.DeleteAsync(toDelete, ct);
        }

        return Result<IndexReport>.Success(new IndexReport(embedded, unchanged, toDelete.Length, embeddingProvider.Model));
    }
}
