using System.ComponentModel.DataAnnotations;
using KB.Domain.Knowledge;
using KB.Domain.Places;

namespace KB.Application.Knowledge;

public sealed class EmbeddingOptions : IValidatableObject
{
    public const string SectionName = "KB:Embedding";
    public const int Dimensions = 768;

    public string Provider { get; set; } = "fake";

    public string ApiKey { get; set; } = string.Empty;

    [Required]
    public string Model { get; set; } = "gemini-embedding-001";

    [Range(1, 30)]
    public int TimeoutSeconds { get; set; } = 5;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.Equals(Provider, "gemini", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(ApiKey))
        {
            yield return new ValidationResult(
                "KB:Embedding:ApiKey is required when Provider is 'gemini'.",
                [nameof(ApiKey)]);
        }
    }
}

public sealed class SearchOptions
{
    public const string SectionName = "KB:Search";

    [Range(0.0, 1.0)]
    public double MinScore { get; set; } = 0.63;

    [Range(10, 1000)]
    public int InternalRateLimitPerMinute { get; set; } = 120;
}

public sealed class EmbeddingProviderException(bool isTransient, int? statusCode = null, string? message = null)
    : Exception(message ?? $"Embedding provider failed (transient={isTransient}, status={statusCode?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "none"}).")
{
    public bool IsTransient { get; } = isTransient;
    public int? StatusCode { get; } = statusCode;
}

public interface IEmbeddingProvider
{
    string Model { get; }

    Task<IReadOnlyList<EmbeddingVector>> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken ct);

    Task<EmbeddingVector> EmbedQueryAsync(string text, CancellationToken ct);
}

public sealed record StoredChunkInfo(
    ChunkSourceType SourceType,
    Guid SourceId,
    string ContentHash,
    string EmbeddingModel);

public sealed record ChunkHit(
    Guid ChunkId,
    Guid PlaceId,
    ChunkSourceType SourceType,
    string Content,
    double Score);

public interface IKnowledgeStore
{
    Task<IReadOnlyList<StoredChunkInfo>> GetChunkInfosAsync(CancellationToken ct);

    Task UpsertAsync(
        IReadOnlyList<(KnowledgeChunkDraft Draft, EmbeddingVector Embedding)> items,
        string model,
        CancellationToken ct);

    Task DeleteAsync(IReadOnlyList<(ChunkSourceType SourceType, Guid SourceId)> keys, CancellationToken ct);

    Task<IReadOnlyList<ChunkHit>> SearchAsync(EmbeddingVector query, string model, int limit, CancellationToken ct);

    Task<IReadOnlyList<ChunkHit>> GetChunksForPlacesAsync(
        IReadOnlyList<Guid> placeIds,
        EmbeddingVector query,
        string model,
        CancellationToken ct);
}

public sealed record ActiveKnowledgeSources(
    IReadOnlyList<Place> Places,
    IReadOnlyList<Narration> Narrations);

public interface IKnowledgeSourceReader
{
    Task<ActiveKnowledgeSources> GetActiveAsync(CancellationToken ct);
}

public interface IQueryEmbeddingCache
{
    bool TryGet(string normalizedQuery, string model, out EmbeddingVector? vector);

    void Set(string normalizedQuery, string model, EmbeddingVector vector);
}

public sealed record IndexReport(int Embedded, int Unchanged, int Deleted, string Model);

public sealed record KnowledgeResult(
    string PlaceSlug,
    string PlaceName,
    string Category,
    string Area,
    string SourceType,
    string? Title,
    string Content,
    double Score,
    string VerificationStatus,
    DateOnly? VerifiedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<string> SourceUrls);
