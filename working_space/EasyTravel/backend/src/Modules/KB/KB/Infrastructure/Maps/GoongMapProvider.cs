using System.Globalization;
using System.Net;
using System.Text.Json;
using KB.Application.Maps;
using KB.Domain.Maps;
using Microsoft.Extensions.Options;

namespace KB.Infrastructure.Maps;

public sealed class GoongMapProvider(
    HttpClient httpClient,
    IOptions<MapsOptions> options) : IPrimaryMapProvider
{
    public const string HttpClientName = "kb-goong";
    private readonly MapsOptions _options = options.Value;

    public async Task<IReadOnlyList<PlacePrediction>> AutocompleteAsync(
        string input,
        GeoPoint bias,
        int radiusKm,
        string? sessionToken,
        CancellationToken ct)
    {
        var query = $"input={Esc(input)}&location={Esc(bias.ToInvariantString())}&radius={radiusKm}&limit=5&api_key={Esc(GetApiKey())}";
        if (!string.IsNullOrWhiteSpace(sessionToken))
        {
            query += $"&sessiontoken={Esc(sessionToken)}";
        }

        using var doc = await SendAndParseAsync($"/Place/AutoComplete?{query}", ct);
        if (!CheckStatus(doc.RootElement))
        {
            return [];
        }

        if (!doc.RootElement.TryGetProperty("predictions", out var preds) || preds.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var results = new List<PlacePrediction>();
        foreach (var item in preds.EnumerateArray())
        {
            var placeId = GetString(item, "place_id");
            var description = GetString(item, "description");
            if (string.IsNullOrWhiteSpace(placeId) || string.IsNullOrWhiteSpace(description))
            {
                continue;
            }

            string mainText = description;
            string? secondaryText = null;
            if (item.TryGetProperty("structured_formatting", out var sf) && sf.ValueKind == JsonValueKind.Object)
            {
                mainText = GetString(sf, "main_text") ?? description;
                secondaryText = GetString(sf, "secondary_text");
            }

            results.Add(new PlacePrediction(placeId, description, mainText, secondaryText));
        }

        return results;
    }

    public async Task<PlaceDetail?> GetPlaceAsync(
        string placeId,
        string? sessionToken,
        CancellationToken ct)
    {
        var query = $"place_id={Esc(placeId)}&api_key={Esc(GetApiKey())}";
        if (!string.IsNullOrWhiteSpace(sessionToken))
        {
            query += $"&sessiontoken={Esc(sessionToken)}";
        }

        using var doc = await SendAndParseAsync($"/Place/Detail?{query}", ct);
        if (!CheckStatus(doc.RootElement))
        {
            return null;
        }

        if (!doc.RootElement.TryGetProperty("result", out var result) || result.ValueKind != JsonValueKind.Object)
        {
            throw new ProviderException(ProviderFailureKind.Transient, 200);
        }

        var id = GetString(result, "place_id") ?? placeId;
        var name = GetString(result, "name") ?? GetString(result, "formatted_address") ?? id;
        var address = GetString(result, "formatted_address") ?? name;
        var location = ParseLocation(result) ?? throw new ProviderException(ProviderFailureKind.Transient, 200);

        return new PlaceDetail(id, name, address, location);
    }

    public async Task<ReverseGeocodeResult?> ReverseGeocodeAsync(
        GeoPoint point,
        CancellationToken ct)
    {
        var query = $"latlng={Esc(point.ToInvariantString())}&api_key={Esc(GetApiKey())}";
        using var doc = await SendAndParseAsync($"/Geocode?{query}", ct);
        if (!CheckStatus(doc.RootElement))
        {
            return null;
        }

        var first = GetFirstResult(doc.RootElement);
        if (first is null)
        {
            return null;
        }

        var address = GetString(first.Value, "formatted_address");
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new ProviderException(ProviderFailureKind.Transient, 200);
        }

        var location = ParseGeometryLocation(first.Value) ?? point;
        return new ReverseGeocodeResult(address, location);
    }

    public async Task<GeocodeResult?> GeocodeAsync(
        string address,
        CancellationToken ct)
    {
        var query = $"address={Esc(address)}&api_key={Esc(GetApiKey())}";
        using var doc = await SendAndParseAsync($"/geocode?{query}", ct);
        if (!CheckStatus(doc.RootElement))
        {
            return null;
        }

        var first = GetFirstResult(doc.RootElement);
        if (first is null)
        {
            return null;
        }

        var formatted = GetString(first.Value, "formatted_address") ?? address;
        var location = ParseGeometryLocation(first.Value) ?? throw new ProviderException(ProviderFailureKind.Transient, 200);
        return new GeocodeResult(formatted, location);
    }

    public async Task<RouteEstimate?> RouteAsync(
        GeoPoint origin,
        GeoPoint destination,
        TravelMode mode,
        CancellationToken ct)
    {
        var query = string.Create(
            CultureInfo.InvariantCulture,
            $"origin={Esc(origin.ToInvariantString())}&destination={Esc(destination.ToInvariantString())}&vehicle={Esc(mode.ToApiValue())}&api_key={Esc(GetApiKey())}");

        using var doc = await SendAndParseAsync($"/Direction?{query}", ct);
        if (!CheckStatus(doc.RootElement))
        {
            return null;
        }

        if (!doc.RootElement.TryGetProperty("routes", out var routes)
            || routes.ValueKind != JsonValueKind.Array
            || routes.GetArrayLength() == 0)
        {
            return null;
        }

        var route = routes[0];
        if (!route.TryGetProperty("legs", out var legs)
            || legs.ValueKind != JsonValueKind.Array
            || legs.GetArrayLength() == 0)
        {
            throw new ProviderException(ProviderFailureKind.Transient, 200);
        }

        var leg = legs[0];
        if (!leg.TryGetProperty("distance", out var distObj)
            || !distObj.TryGetProperty("value", out var distVal)
            || !distVal.TryGetInt32(out var distanceMeters)
            || !leg.TryGetProperty("duration", out var durObj)
            || !durObj.TryGetProperty("value", out var durVal)
            || !durVal.TryGetInt32(out var durationSeconds))
        {
            throw new ProviderException(ProviderFailureKind.Transient, 200);
        }

        string? polyline = null;
        if (route.TryGetProperty("overview_polyline", out var polyObj) && polyObj.ValueKind == JsonValueKind.Object)
        {
            polyline = GetString(polyObj, "points");
        }

        return new RouteEstimate(distanceMeters, durationSeconds, polyline);
    }

    private string GetApiKey()
    {
        if (string.IsNullOrWhiteSpace(_options.GoongApiKey))
        {
            throw new ProviderException(ProviderFailureKind.Auth, null);
        }

        return _options.GoongApiKey;
    }

    private async Task<JsonDocument> SendAndParseAsync(string relativeUrl, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await httpClient.GetAsync(relativeUrl, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ProviderException(ProviderFailureKind.Transient, null);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new ProviderException(MapHttpStatus(response.StatusCode), (int)response.StatusCode);
            }

            try
            {
                await using var stream = await response.Content.ReadAsStreamAsync(ct);
                return await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (JsonException)
            {
                throw new ProviderException(ProviderFailureKind.Transient, (int)response.StatusCode);
            }
        }
    }

    private static ProviderFailureKind MapHttpStatus(HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => ProviderFailureKind.Auth,
        HttpStatusCode.PaymentRequired => ProviderFailureKind.Quota,
        HttpStatusCode.TooManyRequests => ProviderFailureKind.RateLimited,
        HttpStatusCode.NotFound => ProviderFailureKind.NotFound,
        HttpStatusCode.BadRequest => ProviderFailureKind.BadRequest,
        >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError => ProviderFailureKind.BadRequest,
        >= HttpStatusCode.InternalServerError => ProviderFailureKind.Transient,
        _ => ProviderFailureKind.Transient,
    };

    private static bool CheckStatus(JsonElement root)
    {
        if (root.TryGetProperty("error", out var errorObj) && errorObj.ValueKind != JsonValueKind.Null)
        {
            var errText = errorObj.ToString();
            if (errText.Contains("limit", StringComparison.OrdinalIgnoreCase)
                || errText.Contains("quota", StringComparison.OrdinalIgnoreCase))
            {
                throw new ProviderException(ProviderFailureKind.Quota, 200);
            }

            throw new ProviderException(ProviderFailureKind.Transient, 200);
        }

        if (!root.TryGetProperty("status", out var statusProp) || statusProp.ValueKind != JsonValueKind.String)
        {
            return true;
        }

        var status = statusProp.GetString();
        if (string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(status, "ZERO_RESULTS", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "NOT_FOUND", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.Equals(status, "OVER_QUERY_LIMIT", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "REQUEST_DENIED", StringComparison.OrdinalIgnoreCase))
        {
            throw new ProviderException(ProviderFailureKind.Quota, 200);
        }

        throw new ProviderException(ProviderFailureKind.Transient, 200);
    }

    private static JsonElement? GetFirstResult(JsonElement root)
    {
        if (!root.TryGetProperty("results", out var results)
            || results.ValueKind != JsonValueKind.Array
            || results.GetArrayLength() == 0)
        {
            return null;
        }

        return results[0];
    }

    private static GeoPoint? ParseGeometryLocation(JsonElement element)
    {
        return ParseLocation(element);
    }

    private static GeoPoint? ParseLocation(JsonElement element)
    {
        if (!element.TryGetProperty("geometry", out var geometry)
            || !geometry.TryGetProperty("location", out var loc)
            || !loc.TryGetProperty("lat", out var latEl)
            || !loc.TryGetProperty("lng", out var lngEl)
            || !latEl.TryGetDouble(out var lat)
            || !lngEl.TryGetDouble(out var lng))
        {
            return null;
        }

        var result = GeoPoint.Create(lat, lng);
        return result.IsSuccess ? result.Value : null;
    }

    private static string? GetString(JsonElement element, string property)
    {
        return element.TryGetProperty(property, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
    }

    private static string Esc(string value) => Uri.EscapeDataString(value);
}
