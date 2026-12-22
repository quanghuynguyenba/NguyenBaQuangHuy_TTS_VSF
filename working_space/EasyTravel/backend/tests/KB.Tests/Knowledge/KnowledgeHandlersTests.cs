using KB.Application.Knowledge;
using KB.Domain;
using KB.Domain.Knowledge;
using KB.Domain.Places;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace KB.Tests.Knowledge;

public sealed class KnowledgeHandlersTests
{
    private static Place MakePlace(string slug, string name) =>
        Place.Create(
            new PlaceData(
                slug,
                name,
                [],
                PlaceCategory.HistoricSite,
                "Hoàn Kiếm",
                null,
                "1 Đinh Tiên Hoàng, Hoàn Kiếm, Hà Nội",
                21.0285,
                105.8542,
                LocationSource.Manual,
                OpeningHours.Unknown,
                null,
                null,
                60,
                false,
                "Mô tả địa điểm thử nghiệm đủ dài hơn hai mươi ký tự.",
                ["lịch sử"],
                [new SourceRef("https://example.com", "Nguồn")],
                new Verification(VerificationStatus.Unverified, null, null)),
            DateTimeOffset.UtcNow).Value;

    [Fact]
    public async Task Index_second_run_makes_zero_embedding_calls_and_deletes_removed()
    {
        var p1 = MakePlace("van-mieu", "Văn Miếu");
        var reader = new StubSourceReader([p1]);
        var store = new InMemoryKnowledgeStore();
        var embedder = new CountingEmbedder("m1");
        var handler = new IndexKnowledgeHandler(reader, store, embedder);

        var r1 = await handler.HandleAsync(CancellationToken.None);
        Assert.True(r1.IsSuccess);
        Assert.Equal(1, r1.Value.Embedded);
        Assert.Equal(1, embedder.DocumentCalls);

        var r2 = await handler.HandleAsync(CancellationToken.None);
        Assert.Equal(0, r2.Value.Embedded);
        Assert.Equal(1, r2.Value.Unchanged);
        Assert.Equal(1, embedder.DocumentCalls);

        reader.Places = [];
        var r3 = await handler.HandleAsync(CancellationToken.None);
        Assert.Equal(1, r3.Value.Deleted);
    }

    [Fact]
    public async Task Search_returns_503_code_when_embedding_fails_and_filters_min_score()
    {
        var p1 = MakePlace("van-mieu", "Văn Miếu");
        var reader = new StubSourceReader([p1]);
        var store = new InMemoryKnowledgeStore();
        var failing = new CountingEmbedder("m1") { ThrowOnQuery = true };
        var handler = new SearchKnowledgeHandler(
            reader,
            store,
            failing,
            new NoopQueryCache(),
            Options.Create(new SearchOptions { MinScore = 0.63 }),
            NullLogger<SearchKnowledgeHandler>.Instance);

        var res = await handler.HandleAsync("Văn Miếu", 5, CancellationToken.None);
        Assert.False(res.IsSuccess);
        Assert.Equal(KbErrors.KbSearchUnavailable.Code, res.Error.Code);
    }

    [Fact]
    public async Task Search_filters_hits_below_min_score()
    {
        var keep = MakePlace("van-mieu", "Văn Miếu");
        var drop = MakePlace("ho-guom", "Hồ Gươm");
        var reader = new StubSourceReader([keep, drop]);
        var store = new InMemoryKnowledgeStore
        {
            Hits =
            [
                new ChunkHit(Guid.NewGuid(), keep.Id, ChunkSourceType.Place, "Văn Miếu mở cửa", 0.80),
                new ChunkHit(Guid.NewGuid(), drop.Id, ChunkSourceType.Place, "Hồ Gươm", 0.40),
            ],
        };
        var handler = new SearchKnowledgeHandler(
            reader,
            store,
            new CountingEmbedder("m1"),
            new NoopQueryCache(),
            Options.Create(new SearchOptions { MinScore = 0.63 }),
            NullLogger<SearchKnowledgeHandler>.Instance);

        var res = await handler.HandleAsync("địa điểm tham quan", 5, CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Single(res.Value);
        Assert.Equal("van-mieu", res.Value[0].PlaceSlug);
        Assert.True(res.Value[0].Score >= 0.63);
    }

    [Fact]
    public async Task Search_keeps_at_most_two_chunks_per_place()
    {
        var place = MakePlace("van-mieu", "Văn Miếu");
        var reader = new StubSourceReader([place]);
        var store = new InMemoryKnowledgeStore
        {
            Hits =
            [
                new ChunkHit(Guid.NewGuid(), place.Id, ChunkSourceType.Place, "chunk 1", 0.90),
                new ChunkHit(Guid.NewGuid(), place.Id, ChunkSourceType.Narration, "chunk 2", 0.85),
                new ChunkHit(Guid.NewGuid(), place.Id, ChunkSourceType.Place, "chunk 3", 0.80),
            ],
        };
        var handler = new SearchKnowledgeHandler(
            reader,
            store,
            new CountingEmbedder("m1"),
            new NoopQueryCache(),
            Options.Create(new SearchOptions { MinScore = 0.63 }),
            NullLogger<SearchKnowledgeHandler>.Instance);

        var res = await handler.HandleAsync("địa điểm tham quan", 5, CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Equal(2, res.Value.Count);
        Assert.All(res.Value, item => Assert.Equal("van-mieu", item.PlaceSlug));
    }

    private sealed class StubSourceReader(IReadOnlyList<Place> places) : IKnowledgeSourceReader
    {
        public IReadOnlyList<Place> Places { get; set; } = places;

        public Task<ActiveKnowledgeSources> GetActiveAsync(CancellationToken ct) =>
            Task.FromResult(new ActiveKnowledgeSources(Places, []));
    }

    private sealed class CountingEmbedder(string model) : IEmbeddingProvider
    {
        public string Model => model;
        public int DocumentCalls { get; private set; }
        public bool ThrowOnQuery { get; set; }

        public Task<IReadOnlyList<EmbeddingVector>> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken ct)
        {
            DocumentCalls++;
            var vec = new EmbeddingVector(Enumerable.Repeat(0.1f, EmbeddingOptions.Dimensions).ToArray());
            return Task.FromResult<IReadOnlyList<EmbeddingVector>>(texts.Select(_ => vec).ToArray());
        }

        public Task<EmbeddingVector> EmbedQueryAsync(string text, CancellationToken ct)
        {
            if (ThrowOnQuery)
            {
                throw new EmbeddingProviderException(isTransient: true, 503);
            }

            return Task.FromResult(new EmbeddingVector(Enumerable.Repeat(0.1f, EmbeddingOptions.Dimensions).ToArray()));
        }
    }

    private sealed class InMemoryKnowledgeStore : IKnowledgeStore
    {
        private readonly Dictionary<(ChunkSourceType, Guid), StoredChunkInfo> _infos = [];

        public Task<IReadOnlyList<StoredChunkInfo>> GetChunkInfosAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<StoredChunkInfo>>(_infos.Values.ToArray());

        public Task UpsertAsync(IReadOnlyList<(KnowledgeChunkDraft Draft, EmbeddingVector Embedding)> items, string model, CancellationToken ct)
        {
            foreach (var (d, _) in items)
            {
                _infos[(d.SourceType, d.SourceId)] = new StoredChunkInfo(d.SourceType, d.SourceId, d.ContentHash, model);
            }

            return Task.CompletedTask;
        }

        public Task DeleteAsync(IReadOnlyList<(ChunkSourceType SourceType, Guid SourceId)> keys, CancellationToken ct)
        {
            foreach (var k in keys)
            {
                _infos.Remove(k);
            }

            return Task.CompletedTask;
        }

        public IReadOnlyList<ChunkHit> Hits { get; set; } = [];

        public Task<IReadOnlyList<ChunkHit>> SearchAsync(EmbeddingVector query, string model, int limit, CancellationToken ct) =>
            Task.FromResult(Hits);

        public Task<IReadOnlyList<ChunkHit>> GetChunksForPlacesAsync(IReadOnlyList<Guid> placeIds, EmbeddingVector query, string model, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ChunkHit>>([]);
    }

    private sealed class NoopQueryCache : IQueryEmbeddingCache
    {
        public bool TryGet(string normalizedQuery, string model, out EmbeddingVector? vector)
        {
            vector = null;
            return false;
        }

        public void Set(string normalizedQuery, string model, EmbeddingVector vector)
        {
        }
    }
}
