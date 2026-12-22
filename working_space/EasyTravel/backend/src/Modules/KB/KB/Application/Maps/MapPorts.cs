using KB.Domain.Maps;

namespace KB.Application.Maps;

public sealed record MapResult<T>(T Value, MapProvider Provider);

public interface IPrimaryMapProvider
{
    Task<IReadOnlyList<PlacePrediction>> AutocompleteAsync(
        string input,
        GeoPoint bias,
        int radiusKm,
        string? sessionToken,
        CancellationToken ct);

    Task<PlaceDetail?> GetPlaceAsync(string placeId, string? sessionToken, CancellationToken ct);

    Task<ReverseGeocodeResult?> ReverseGeocodeAsync(GeoPoint point, CancellationToken ct);

    Task<GeocodeResult?> GeocodeAsync(string address, CancellationToken ct);

    Task<RouteEstimate?> RouteAsync(
        GeoPoint origin,
        GeoPoint destination,
        TravelMode mode,
        CancellationToken ct);
}

public interface IFallbackMapProvider
{
    Task<ReverseGeocodeResult?> ReverseGeocodeAsync(GeoPoint point, CancellationToken ct);

    Task<GeocodeResult?> GeocodeAsync(string address, CancellationToken ct);

    Task<RouteEstimate?> RouteAsync(
        GeoPoint origin,
        GeoPoint destination,
        CancellationToken ct);
}

public interface IMapCache
{
    bool TryGet<T>(string key, out T? value);

    void Set<T>(string key, T value, TimeSpan ttl);
}
