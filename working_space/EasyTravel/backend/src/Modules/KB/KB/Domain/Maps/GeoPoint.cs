using System.Globalization;
using Shared.Kernel;

namespace KB.Domain.Maps;

public readonly record struct GeoPoint(double Lat, double Lng)
{
    public const double MinVietnamLat = 8.0;
    public const double MaxVietnamLat = 24.0;
    public const double MinVietnamLng = 102.0;
    public const double MaxVietnamLng = 110.0;

    public static Result<GeoPoint> Create(double lat, double lng)
    {
        if (double.IsNaN(lat) || double.IsInfinity(lat) || double.IsNaN(lng) || double.IsInfinity(lng))
        {
            return Result<GeoPoint>.Failure(KbErrors.InvalidCoordinates);
        }

        if (lat is < MinVietnamLat or > MaxVietnamLat || lng is < MinVietnamLng or > MaxVietnamLng)
        {
            return Result<GeoPoint>.Failure(KbErrors.InvalidCoordinates);
        }

        return Result<GeoPoint>.Success(new GeoPoint(lat, lng));
    }

    public static Result<GeoPoint> Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<GeoPoint>.Failure(KbErrors.InvalidCoordinates);
        }

        var parts = value.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            return Result<GeoPoint>.Failure(KbErrors.InvalidCoordinates);
        }

        if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
            || !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lng))
        {
            return Result<GeoPoint>.Failure(KbErrors.InvalidCoordinates);
        }

        return Create(lat, lng);
    }

    public GeoPoint Rounded(int digits = 5) =>
        new(Math.Round(Lat, digits, MidpointRounding.AwayFromZero), Math.Round(Lng, digits, MidpointRounding.AwayFromZero));

    public string ToInvariantString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Lat},{Lng}");
}
