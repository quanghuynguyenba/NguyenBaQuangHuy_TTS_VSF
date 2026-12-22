using System.Data;
using KB.Application.Knowledge;
using KB.Domain.Knowledge;
using KB.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Npgsql;
using NpgsqlTypes;

namespace KB.Infrastructure.Knowledge;

public sealed class QueryEmbeddingCache : IQueryEmbeddingCache, IDisposable
{
    public const int MaxEntries = 1000;
    public static readonly TimeSpan Ttl = TimeSpan.FromHours(1);

    private readonly MemoryCache _cache = new(new MemoryCacheOptions
    {
        SizeLimit = MaxEntries,
    });

    public bool TryGet(string normalizedQuery, string model, out EmbeddingVector? vector) =>
        _cache.TryGetValue(Key(normalizedQuery, model), out vector);

    public void Set(string normalizedQuery, string model, EmbeddingVector vector) =>
        _cache.Set(Key(normalizedQuery, model), vector, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = Ttl,
            Size = 1,
        });

    public void Dispose() => _cache.Dispose();

    private static string Key(string normalizedQuery, string model) => $"{model}\n{normalizedQuery}";
}

public sealed class EfKnowledgeSourceReader(KbDbContext dbContext) : IKnowledgeSourceReader
{
    public async Task<ActiveKnowledgeSources> GetActiveAsync(CancellationToken ct)
    {
        var places = await dbContext.Places
            .AsNoTracking()
            .Where(p => p.IsActive)
            .ToListAsync(ct);

        var narrations = await dbContext.Narrations
            .AsNoTracking()
            .Where(n => n.IsActive)
            .ToListAsync(ct);

        return new ActiveKnowledgeSources(places, narrations);
    }
}

public sealed class NpgsqlKnowledgeStore(KbDbContext dbContext) : IKnowledgeStore
{
    public async Task<IReadOnlyList<StoredChunkInfo>> GetChunkInfosAsync(CancellationToken ct)
    {
        var conn = await OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT source_type, source_id, content_hash, embedding_model FROM kb.knowledge_chunks;";

        var results = new List<StoredChunkInfo>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            results.Add(new StoredChunkInfo(
                ChunkSourceTypeExtensions.Parse(reader.GetString(0)),
                reader.GetGuid(1),
                reader.GetString(2).Trim(),
                reader.GetString(3)));
        }

        return results;
    }

    public async Task UpsertAsync(
        IReadOnlyList<(KnowledgeChunkDraft Draft, EmbeddingVector Embedding)> items,
        string model,
        CancellationToken ct)
    {
        if (items.Count == 0)
        {
            return;
        }

        var conn = await OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        foreach (var (draft, embedding) in items)
        {
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO kb.knowledge_chunks
                    (id, source_type, source_id, place_id, content, content_hash, embedding, embedding_model, created_at, updated_at)
                VALUES
                    (@id, @sourceType, @sourceId, @placeId, @content, @contentHash, @embedding::vector, @model, now(), now())
                ON CONFLICT (source_type, source_id) DO UPDATE SET
                    place_id = EXCLUDED.place_id,
                    content = EXCLUDED.content,
                    content_hash = EXCLUDED.content_hash,
                    embedding = EXCLUDED.embedding,
                    embedding_model = EXCLUDED.embedding_model,
                    updated_at = now();
                """;
            cmd.Parameters.AddWithValue("id", Guid.NewGuid());
            cmd.Parameters.AddWithValue("sourceType", draft.SourceType.ToApiValue());
            cmd.Parameters.AddWithValue("sourceId", draft.SourceId);
            cmd.Parameters.AddWithValue("placeId", draft.PlaceId);
            cmd.Parameters.AddWithValue("content", draft.Content);
            cmd.Parameters.AddWithValue("contentHash", draft.ContentHash);
            cmd.Parameters.AddWithValue("embedding", VectorText.Format(embedding));
            cmd.Parameters.AddWithValue("model", model);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
    }

    public async Task DeleteAsync(
        IReadOnlyList<(ChunkSourceType SourceType, Guid SourceId)> keys,
        CancellationToken ct)
    {
        if (keys.Count == 0)
        {
            return;
        }

        var conn = await OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        foreach (var (sourceType, sourceId) in keys)
        {
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM kb.knowledge_chunks WHERE source_type = @sourceType AND source_id = @sourceId;";
            cmd.Parameters.AddWithValue("sourceType", sourceType.ToApiValue());
            cmd.Parameters.AddWithValue("sourceId", sourceId);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<ChunkHit>> SearchAsync(
        EmbeddingVector query,
        string model,
        int limit,
        CancellationToken ct)
    {
        var conn = await OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT c.id, c.place_id, c.source_type, c.content, 1 - (c.embedding <=> @q::vector) AS score
            FROM kb.knowledge_chunks c
            JOIN kb.places p ON p.id = c.place_id AND p.is_active
            WHERE c.embedding_model = @model
            ORDER BY c.embedding <=> @q::vector
            LIMIT @limit;
            """;
        cmd.Parameters.AddWithValue("q", VectorText.Format(query));
        cmd.Parameters.AddWithValue("model", model);
        cmd.Parameters.AddWithValue("limit", limit);

        return await ReadHitsAsync(cmd, ct);
    }

    public async Task<IReadOnlyList<ChunkHit>> GetChunksForPlacesAsync(
        IReadOnlyList<Guid> placeIds,
        EmbeddingVector query,
        string model,
        CancellationToken ct)
    {
        if (placeIds.Count == 0)
        {
            return [];
        }

        var conn = await OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT c.id, c.place_id, c.source_type, c.content, 1 - (c.embedding <=> @q::vector) AS score
            FROM kb.knowledge_chunks c
            JOIN kb.places p ON p.id = c.place_id AND p.is_active
            WHERE c.embedding_model = @model AND c.place_id = ANY(@ids);
            """;
        cmd.Parameters.AddWithValue("q", VectorText.Format(query));
        cmd.Parameters.AddWithValue("model", model);
        cmd.Parameters.Add(new NpgsqlParameter("ids", NpgsqlDbType.Array | NpgsqlDbType.Uuid) { Value = placeIds.ToArray() });

        return await ReadHitsAsync(cmd, ct);
    }

    private async Task<NpgsqlConnection> OpenConnectionAsync(CancellationToken ct)
    {
        var conn = (NpgsqlConnection)dbContext.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
        {
            await conn.OpenAsync(ct);
        }

        return conn;
    }

    private static async Task<IReadOnlyList<ChunkHit>> ReadHitsAsync(NpgsqlCommand cmd, CancellationToken ct)
    {
        var hits = new List<ChunkHit>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            hits.Add(new ChunkHit(
                reader.GetGuid(0),
                reader.GetGuid(1),
                ChunkSourceTypeExtensions.Parse(reader.GetString(2)),
                reader.GetString(3),
                reader.IsDBNull(4) ? 0.0 : reader.GetDouble(4)));
        }

        return hits;
    }
}
