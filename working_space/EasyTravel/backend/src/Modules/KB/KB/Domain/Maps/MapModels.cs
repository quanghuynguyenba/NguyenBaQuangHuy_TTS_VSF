namespace KB.Domain.Maps;

public sealed record PlacePrediction(
    string PlaceId,
    string Description,
    string MainText,
    string? SecondaryText);

public sealed record PlaceDetail(
    string PlaceId,
    string Name,
    string Address,
    GeoPoint Location);

public sealed record ReverseGeocodeResult(
    string Address,
    GeoPoint Location);

public sealed record GeocodeResult(
    string FormattedAddress,
    GeoPoint Location);

public sealed record RouteEstimate(
    int DistanceMeters,
    int DurationSeconds,
    string? Polyline);
