using Shared.Kernel;

namespace KB.Domain.Knowledge;

public enum ChunkSourceType
{
    Place,
    Narration,
}

public static class ChunkSourceTypeExtensions
{
    public static string ToApiValue(this ChunkSourceType type) =>
        type == ChunkSourceType.Place ? "place" : "narration";

    public static ChunkSourceType Parse(string value) =>
        string.Equals(value, "narration", StringComparison.OrdinalIgnoreCase)
            ? ChunkSourceType.Narration
            : ChunkSourceType.Place;
}

public sealed record KnowledgeChunkDraft(
    ChunkSourceType SourceType,
    Guid SourceId,
    Guid PlaceId,
    string Content,
    string ContentHash);

public sealed record EmbeddingVector(IReadOnlyList<float> Values)
{
    public static Result<EmbeddingVector> Create(IReadOnlyList<float> values, int expectedDimensions)
    {
        if (values is null || values.Count != expectedDimensions)
        {
            return Result<EmbeddingVector>.Failure(KbErrors.EmbeddingFailed);
        }

        for (var i = 0; i < values.Count; i++)
        {
            if (float.IsNaN(values[i]) || float.IsInfinity(values[i]))
            {
                return Result<EmbeddingVector>.Failure(KbErrors.EmbeddingFailed);
            }
        }

        return Result<EmbeddingVector>.Success(new EmbeddingVector(values.ToArray()));
    }
}
