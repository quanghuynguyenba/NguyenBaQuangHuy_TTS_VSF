using KB.Application.Maps;
using KB.Domain;
using KB.Domain.Maps;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace KB.Tests.Maps;

public sealed class MapServiceTests
{
    private static readonly GeoPoint Hanoi = new(21.0285, 105.8542);
    private static readonly GeoPoint Mausoleum = new(21.0368, 105.8346);

    private static (MapService Service, FakePrimaryMapProvider Primary, FakeFallbackMapProvider Fallback, DictionaryMapCache Cache, GoongCircuitBreaker Breaker, RecordingLogger<MapService> Logger) Create(
        bool fallbackEnabled = true,
        bool missingKey = false)
    {
        var primary = new FakePrimaryMapProvider();
        var fallback = new FakeFallbackMapProvider();
        var cache = new DictionaryMapCache();
        var breaker = new GoongCircuitBreaker(new FakeTimeProvider());
        if (missingKey)
        {
            breaker.MarkMissingKey();
        }

        var options = Options.Create(new MapsOptions
        {
            GoongApiKey = missingKey ? "" : "test-key",
            ContactEmail = "test@example.com",
            FallbackEnabled = fallbackEnabled,
        });
        var logger = new RecordingLogger<MapService>();
        var service = new MapService(primary, fallback, cache, breaker, options, logger);
        return (service, primary, fallback, cache, breaker, logger);
    }

    [Fact]
    public async Task Autocomplete_short_input_returns_empty_without_calls()
    {
        var (service, primary, _, _, _, _) = Create();

        var result = await service.AutocompleteAsync("  hn ", null, CancellationToken.None);

        Assert.Empty(result.Value);
        Assert.Equal(MapProvider.None, result.Provider);
        Assert.Equal(0, primary.Calls);
    }

    [Fact]
    public async Task Autocomplete_primary_failure_returns_empty_none_and_is_not_cached()
    {
        var (service, primary, _, cache, _, _) = Create();
        primary.ThrowOnNext = new ProviderException(ProviderFailureKind.Transient, 500);

        var result = await service.AutocompleteAsync("hoan kiem", null, CancellationToken.None);

        Assert.Empty(result.Value);
        Assert.Equal(MapProvider.None, result.Provider);
        Assert.Empty(cache.Entries);
    }

    [Fact]
    public async Task Place_detail_primary_failure_returns_map_unavailable()
    {
        var (service, primary, _, _, _, _) = Create();
        primary.ThrowOnNext = new ProviderException(ProviderFailureKind.Transient, 503);

        var result = await service.GetPlaceAsync("pid-1", null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KbErrors.MapUnavailable.Code, result.Error.Code);
    }

    [Fact]
    public async Task Place_detail_not_found_returns_not_found_and_does_not_trip_breaker()
    {
        var (service, primary, _, _, breaker, _) = Create();
        primary.PlaceDetailResult = null;

        var result = await service.GetPlaceAsync("missing", null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KbErrors.MapPlaceNotFound.Code, result.Error.Code);
        Assert.False(breaker.IsOpen);
    }

    [Fact]
    public async Task Reverse_geocode_empty_goong_falls_back_to_osm()
    {
        var (service, primary, fallback, _, _, _) = Create();
        primary.ReverseResult = null;
        fallback.ReverseResult = new ReverseGeocodeResult("Hồ Gươm, Hà Nội", Hanoi);

        var result = await service.ReverseGeocodeAsync(Hanoi, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(MapProvider.Osm, result.Value.Provider);
        Assert.Equal(1, primary.Calls);
        Assert.Equal(1, fallback.Calls);
    }

    [Fact]
    public async Task Geocode_empty_goong_falls_back_to_osm()
    {
        var (service, primary, fallback, _, _, _) = Create();
        fallback.GeocodeResult = new GeocodeResult("58 Quốc Tử Giám, Hà Nội", Hanoi);

        var result = await service.GeocodeAsync("58 Quốc Tử Giám", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(MapProvider.Osm, result.Value.Provider);
        Assert.Equal(1, primary.Calls);
        Assert.Equal(1, fallback.Calls);
    }

    [Fact]
    public async Task Route_empty_goong_falls_back_to_osm()
    {
        var (service, primary, fallback, _, _, _) = Create();
        primary.RouteResult = null;
        fallback.RouteResult = new RouteEstimate(2300, 500, "poly");

        var result = await service.EstimateRouteAsync(Hanoi, Mausoleum, TravelMode.Car, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(MapProvider.Osm, result.Value.Provider);
        Assert.Equal(1, primary.Calls);
        Assert.Equal(1, fallback.Calls);
    }

    [Fact]
    public async Task Reverse_geocode_falls_back_to_osm_when_breaker_open_without_calling_primary()
    {
        var (service, primary, fallback, _, breaker, _) = Create();
        breaker.RecordFailure(ProviderFailureKind.Quota);
        fallback.ReverseResult = new ReverseGeocodeResult("Hồ Gươm, Hà Nội", Hanoi);

        var result = await service.ReverseGeocodeAsync(Hanoi, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(MapProvider.Osm, result.Value.Provider);
        Assert.Equal(0, primary.Calls);
        Assert.Equal(1, fallback.Calls);
    }

    [Fact]
    public async Task Route_falls_back_to_osm_on_transient_failure()
    {
        var (service, primary, fallback, cache, _, _) = Create();
        primary.ThrowOnNext = new ProviderException(ProviderFailureKind.Transient, 502);
        fallback.RouteResult = new RouteEstimate(2300, 500, "poly");

        var result = await service.EstimateRouteAsync(Hanoi, Mausoleum, TravelMode.Car, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(MapProvider.Osm, result.Value.Provider);
        Assert.Equal(TimeSpan.FromHours(1), Assert.Single(cache.Entries).Value.Ttl);
    }

    [Fact]
    public async Task Fallback_disabled_returns_map_unavailable()
    {
        var (service, primary, fallback, _, _, _) = Create(fallbackEnabled: false);
        primary.ThrowOnNext = new ProviderException(ProviderFailureKind.Transient, 500);

        var result = await service.ReverseGeocodeAsync(Hanoi, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KbErrors.MapUnavailable.Code, result.Error.Code);
        Assert.Equal(0, fallback.Calls);
    }

    [Fact]
    public async Task Cache_hit_skips_providers()
    {
        var (service, primary, _, _, _, _) = Create();
        primary.RouteResult = new RouteEstimate(1500, 300, "abc");

        var first = await service.EstimateRouteAsync(Hanoi, Mausoleum, TravelMode.Car, CancellationToken.None);
        var second = await service.EstimateRouteAsync(Hanoi, Mausoleum, TravelMode.Car, CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(1, primary.Calls);
    }

    [Fact]
    public async Task Missing_key_goes_straight_to_fallback()
    {
        var (service, primary, fallback, _, _, _) = Create(missingKey: true);
        fallback.GeocodeResult = new GeocodeResult("58 Quốc Tử Giám, Hà Nội", Hanoi);

        var result = await service.GeocodeAsync("58 Quốc Tử Giám", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(MapProvider.Osm, result.Value.Provider);
        Assert.Equal(0, primary.Calls);
        Assert.Equal(1, fallback.Calls);
    }

    [Fact]
    public async Task Cancellation_does_not_record_failure()
    {
        var (service, primary, _, _, breaker, _) = Create();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        primary.ThrowOnNext = new OperationCanceledException(cts.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.ReverseGeocodeAsync(Hanoi, cts.Token));
        Assert.False(breaker.IsOpen);
    }

    [Fact]
    public async Task Logs_do_not_contain_input_or_coordinates()
    {
        var (service, primary, _, _, _, logger) = Create();
        primary.ReverseResult = new ReverseGeocodeResult("58 Quốc Tử Giám", Hanoi);

        await service.ReverseGeocodeAsync(Hanoi, CancellationToken.None);
        await service.AutocompleteAsync("van mieu bi mat", null, CancellationToken.None);

        var joined = string.Join('\n', logger.Messages);
        Assert.DoesNotContain("21.0285", joined, StringComparison.Ordinal);
        Assert.DoesNotContain("105.8542", joined, StringComparison.Ordinal);
        Assert.DoesNotContain("van mieu bi mat", joined, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FakePrimaryMapProvider : IPrimaryMapProvider
    {
        public int Calls { get; private set; }
        public Exception? ThrowOnNext { get; set; }
        public PlaceDetail? PlaceDetailResult { get; set; }
        public ReverseGeocodeResult? ReverseResult { get; set; }
        public RouteEstimate? RouteResult { get; set; }

        private void Step()
        {
            Calls++;
            if (ThrowOnNext is not null)
            {
                var ex = ThrowOnNext;
                ThrowOnNext = null;
                throw ex;
            }
        }

        public Task<IReadOnlyList<PlacePrediction>> AutocompleteAsync(string input, GeoPoint bias, int radiusKm, string? sessionToken, CancellationToken ct)
        {
            Step();
            return Task.FromResult<IReadOnlyList<PlacePrediction>>([]);
        }

        public Task<PlaceDetail?> GetPlaceAsync(string placeId, string? sessionToken, CancellationToken ct)
        {
            Step();
            return Task.FromResult(PlaceDetailResult);
        }

        public Task<ReverseGeocodeResult?> ReverseGeocodeAsync(GeoPoint point, CancellationToken ct)
        {
            Step();
            return Task.FromResult(ReverseResult);
        }

        public Task<GeocodeResult?> GeocodeAsync(string address, CancellationToken ct)
        {
            Step();
            return Task.FromResult<GeocodeResult?>(null);
        }

        public Task<RouteEstimate?> RouteAsync(GeoPoint origin, GeoPoint destination, TravelMode mode, CancellationToken ct)
        {
            Step();
            return Task.FromResult(RouteResult);
        }
    }

    private sealed class FakeFallbackMapProvider : IFallbackMapProvider
    {
        public int Calls { get; private set; }
        public ReverseGeocodeResult? ReverseResult { get; set; }
        public GeocodeResult? GeocodeResult { get; set; }
        public RouteEstimate? RouteResult { get; set; }

        public Task<ReverseGeocodeResult?> ReverseGeocodeAsync(GeoPoint point, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(ReverseResult);
        }

        public Task<GeocodeResult?> GeocodeAsync(string address, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(GeocodeResult);
        }

        public Task<RouteEstimate?> RouteAsync(GeoPoint origin, GeoPoint destination, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(RouteResult);
        }
    }

    private sealed class DictionaryMapCache : IMapCache
    {
        public Dictionary<string, (object Value, TimeSpan Ttl)> Entries { get; } = new(StringComparer.Ordinal);

        public bool TryGet<T>(string key, out T? value)
        {
            if (Entries.TryGetValue(key, out var entry) && entry.Value is T typed)
            {
                value = typed;
                return true;
            }

            value = default;
            return false;
        }

        public void Set<T>(string key, T value, TimeSpan ttl)
        {
            Entries[key] = (value!, ttl);
        }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }
}
