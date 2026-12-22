using KB.Application.Maps;
using KB.Domain;
using KB.Domain.Maps;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Shared.Kernel;

namespace KB.Api;

public static class MapsEndpoints
{
    public const int MaxAutocompleteInputLength = 120;
    public const int MaxPlaceIdLength = 200;

    public static RouteGroupBuilder MapMapsEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/autocomplete", AutocompleteAsync);
        group.MapGet("/places/{placeId}", GetPlaceAsync);
        group.MapGet("/reverse-geocode", ReverseGeocodeAsync);
        group.MapGet("/route", RouteAsync);
        return group;
    }

    public static RouteGroupBuilder MapInternalMapsEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/route", RouteAsync);
        return group;
    }

    private static async Task<IResult> AutocompleteAsync(
        string? input,
        string? sessionToken,
        MapService mapService,
        CancellationToken ct)
    {
        if (input is null)
        {
            return ToProblem(KbErrors.InvalidInput);
        }

        if (input.Length > MaxAutocompleteInputLength)
        {
            return ToProblem(KbErrors.InvalidInput);
        }

        if (!string.IsNullOrWhiteSpace(sessionToken) && !Guid.TryParse(sessionToken, out _))
        {
            return ToProblem(KbErrors.InvalidInput);
        }

        var result = await mapService.AutocompleteAsync(input, sessionToken, ct);
        return Results.Ok(AutocompleteResponse.FromResult(result));
    }

    private static async Task<IResult> GetPlaceAsync(
        string placeId,
        string? sessionToken,
        MapService mapService,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(placeId) || placeId.Length > MaxPlaceIdLength)
        {
            return ToProblem(KbErrors.InvalidInput);
        }

        if (!string.IsNullOrWhiteSpace(sessionToken) && !Guid.TryParse(sessionToken, out _))
        {
            return ToProblem(KbErrors.InvalidInput);
        }

        var result = await mapService.GetPlaceAsync(placeId, sessionToken, ct);
        return result.IsSuccess
            ? Results.Ok(PlaceDetailResponse.FromResult(result.Value))
            : ToProblem(result.Error);
    }

    private static async Task<IResult> ReverseGeocodeAsync(
        double? lat,
        double? lng,
        MapService mapService,
        CancellationToken ct)
    {
        if (lat is null || lng is null)
        {
            return ToProblem(KbErrors.InvalidCoordinates);
        }

        var pointResult = GeoPoint.Create(lat.Value, lng.Value);
        if (!pointResult.IsSuccess)
        {
            return ToProblem(pointResult.Error);
        }

        var result = await mapService.ReverseGeocodeAsync(pointResult.Value, ct);
        return result.IsSuccess
            ? Results.Ok(ReverseGeocodeResponse.FromResult(result.Value))
            : ToProblem(result.Error);
    }

    private static async Task<IResult> RouteAsync(
        string? origin,
        string? destination,
        string? mode,
        MapService mapService,
        CancellationToken ct)
    {
        var originResult = GeoPoint.Parse(origin);
        if (!originResult.IsSuccess)
        {
            return ToProblem(originResult.Error);
        }

        var destResult = GeoPoint.Parse(destination);
        if (!destResult.IsSuccess)
        {
            return ToProblem(destResult.Error);
        }

        if (!TravelModeExtensions.TryParse(mode, out var travelMode))
        {
            return ToProblem(KbErrors.InvalidInput);
        }

        var result = await mapService.EstimateRouteAsync(
            originResult.Value,
            destResult.Value,
            travelMode,
            ct);

        return result.IsSuccess
            ? Results.Ok(RouteResponse.FromResult(result.Value))
            : ToProblem(result.Error);
    }

    private static IResult ToProblem(Error error)
    {
        var status = error.Code switch
        {
            "INVALID_INPUT" or "INVALID_COORDINATES" => StatusCodes.Status400BadRequest,
            "MAP_PLACE_NOT_FOUND" => StatusCodes.Status404NotFound,
            "MAP_UNAVAILABLE" => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError,
        };

        return Results.Problem(
            title: error.Message,
            statusCode: status,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = error.Code,
            });
    }
}
