using KB.Application.Import;
using KB.Application.Maps;
using KB.Domain.Maps;
using KB.Domain.Places;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace KB.Tests.Import;

public sealed class ImportAndGeocodeTests
{
    private static PlaceDto MakePlace(string slug, LocationDto? location = null, string? locationSource = null) =>
        new(
            slug,
            "Địa điểm thử nghiệm",
            [],
            "historic_site",
            "Hoàn Kiếm",
            null,
            "1 Đinh Tiên Hoàng, Hoàn Kiếm, Hà Nội",
            location,
            locationSource,
            null,
            null,
            null,
            60,
            false,
            "Mô tả thử nghiệm đủ dài hơn hai mươi ký tự để hợp lệ.",
            ["lịch sử"],
            [new SourceRefDto("https://example.com", "Nguồn test")],
            new VerificationDto("unverified", null, null));

    [Fact]
    public async Task Deactivates_removed_place_and_keeps_existing_on_reimport()
    {
        var store = new InMemoryKbStore();
        var source = new InMemoryDatasetSource(new KbDataset(
            [MakePlace("place-a", new(21.0285, 105.8542), "manual"), MakePlace("place-b", new(21.0295, 105.8552), "manual")],
            [],
            new Dictionary<string, string>(),
            []));

        var handler = new ImportKbDatasetHandler(source, new KbDatasetValidator(), store, new FakeTimeProvider());
        var first = await handler.HandleAsync("mem", CancellationToken.None);
        Assert.True(first.IsSuccess);
        Assert.Equal(2, first.Value.Created);

        source.Current = new KbDataset(
            [MakePlace("place-a", new(21.0285, 105.8542), "manual")],
            [],
            new Dictionary<string, string>(),
            []);
        var second = await handler.HandleAsync("mem", CancellationToken.None);
        Assert.True(second.IsSuccess);
        Assert.Equal(1, second.Value.Deactivated);
        Assert.Equal(1, second.Value.Unchanged);
        Assert.False(store.Places.Single(p => p.Slug == "place-b").IsActive);
    }

    [Fact]
    public async Task Geocode_fills_only_missing_locations()
    {
        var existing = MakePlace("already-set", new(21.0285, 105.8542), "manual");
        var missing = MakePlace("needs-geo");
        var source = new InMemoryDatasetSource(new KbDataset([existing, missing], [], new Dictionary<string, string>(), []));

        var breaker = new GoongCircuitBreaker(new FakeTimeProvider());
        var mapService = new MapService(
            new StubPrimaryGeocode(new GeocodeResult("Hà Nội", new(21.03, 105.85))),
            new StubFallbackGeocode(),
            new NoopCache(),
            breaker,
            Options.Create(new MapsOptions { GoongApiKey = "k", ContactEmail = "test@example.com" }),
            NullLogger<MapService>.Instance);

        var handler = new GeocodeDatasetHandler(source, mapService);
        var report = await handler.HandleAsync("mem", CancellationToken.None);

        Assert.Equal(1, report.Filled);
        Assert.Equal(1, report.Skipped);
        Assert.Equal(0, report.Failed);
        Assert.Equal("goong", source.WrittenPlaces![1].LocationSource);
        Assert.Equal(21.0285, source.WrittenPlaces[0].Location!.Lat);
    }

    private sealed class InMemoryDatasetSource(KbDataset initial) : IKbDatasetSource
    {
        public KbDataset Current { get; set; } = initial;
        public IReadOnlyList<PlaceDto>? WrittenPlaces { get; private set; }

        public Task<KbDataset> ReadAsync(string directory, CancellationToken ct) => Task.FromResult(Current);

        public Task WritePlacesAsync(string directory, IReadOnlyList<PlaceDto> places, CancellationToken ct)
        {
            WrittenPlaces = places;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryKbStore : IKbStore
    {
        public List<Place> Places { get; } = [];
        public List<Narration> Narrations { get; } = [];

        public Task<IReadOnlyList<Place>> GetAllPlacesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<Place>>(Places);
        public Task<IReadOnlyList<Narration>> GetAllNarrationsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<Narration>>(Narrations);
        public void Add(Place place) => Places.Add(place);
        public void Add(Narration narration) => Narrations.Add(narration);
        public Task<IKbTransaction> BeginTransactionAsync(CancellationToken ct) => Task.FromResult<IKbTransaction>(new NoopTx());
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;

        private sealed class NoopTx : IKbTransaction
        {
            public Task CommitAsync(CancellationToken ct) => Task.CompletedTask;
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private sealed class StubPrimaryGeocode(GeocodeResult result) : IPrimaryMapProvider
    {
        public Task<IReadOnlyList<PlacePrediction>> AutocompleteAsync(string input, GeoPoint bias, int radiusKm, string? sessionToken, CancellationToken ct) => throw new NotSupportedException();
        public Task<PlaceDetail?> GetPlaceAsync(string placeId, string? sessionToken, CancellationToken ct) => throw new NotSupportedException();
        public Task<ReverseGeocodeResult?> ReverseGeocodeAsync(GeoPoint point, CancellationToken ct) => throw new NotSupportedException();
        public Task<GeocodeResult?> GeocodeAsync(string address, CancellationToken ct) => Task.FromResult<GeocodeResult?>(result);
        public Task<RouteEstimate?> RouteAsync(GeoPoint origin, GeoPoint destination, TravelMode mode, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class StubFallbackGeocode : IFallbackMapProvider
    {
        public Task<ReverseGeocodeResult?> ReverseGeocodeAsync(GeoPoint point, CancellationToken ct) => Task.FromResult<ReverseGeocodeResult?>(null);
        public Task<GeocodeResult?> GeocodeAsync(string address, CancellationToken ct) => Task.FromResult<GeocodeResult?>(null);
        public Task<RouteEstimate?> RouteAsync(GeoPoint origin, GeoPoint destination, CancellationToken ct) => Task.FromResult<RouteEstimate?>(null);
    }

    private sealed class NoopCache : IMapCache
    {
        public bool TryGet<T>(string key, out T? value)
        {
            value = default;
            return false;
        }

        public void Set<T>(string key, T value, TimeSpan ttl)
        {
        }
    }
}
