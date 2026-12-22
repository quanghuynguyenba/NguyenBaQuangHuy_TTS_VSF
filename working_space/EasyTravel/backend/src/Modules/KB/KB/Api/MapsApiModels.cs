using KB.Application.Maps;
using KB.Domain.Maps;

namespace KB.Api;

public sealed record GeoPointResponse(double Lat, double Lng)
{
    public static GeoPointResponse FromDomain(GeoPoint point) => new(point.Lat, point.Lng);
}

public sealed record PlacePredictionResponse(
    string PlaceId,
    string Description,
    string MainText,
    string? SecondaryText);

public sealed record AutocompleteResponse(
    IReadOnlyList<PlacePredictionResponse> Predictions,
    string Provider)
{
    public static AutocompleteResponse FromResult(MapResult<IReadOnlyList<PlacePrediction>> result) =>
        new(
            result.Value
                .Select(p => new PlacePredictionResponse(p.PlaceId, p.Description, p.MainText, p.SecondaryText))
                .ToArray(),
            result.Provider.ToApiValue());
}

public sealed record PlaceDetailResponse(
    string PlaceId,
    string Name,
    string Address,
    GeoPointResponse Location,
    string Provider)
{
    public static PlaceDetailResponse FromResult(MapResult<PlaceDetail> result) =>
        new(
            result.Value.PlaceId,
            result.Value.Name,
            result.Value.Address,
            GeoPointResponse.FromDomain(result.Value.Location),
            result.Provider.ToApiValue());
}

public sealed record ReverseGeocodeResponse(
    string Address,
    GeoPointResponse Location,
    string Provider)
{
    public static ReverseGeocodeResponse FromResult(MapResult<ReverseGeocodeResult> result) =>
        new(
            result.Value.Address,
            GeoPointResponse.FromDomain(result.Value.Location),
            result.Provider.ToApiValue());
}

public sealed record RouteResponse(
    int DistanceMeters,
    int DurationSeconds,
    string? Polyline,
    string Provider)
{
    public static RouteResponse FromResult(MapResult<RouteEstimate> result) =>
        new(
            result.Value.DistanceMeters,
            result.Value.DurationSeconds,
            result.Value.Polyline,
            result.Provider.ToApiValue());
}
