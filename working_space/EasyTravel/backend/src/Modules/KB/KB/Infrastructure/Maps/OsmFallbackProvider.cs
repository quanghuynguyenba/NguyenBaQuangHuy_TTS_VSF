using System.Globalization;
using System.Text.Json;
using KB.Application.Maps;
using KB.Domain.Maps;
using Microsoft.Extensions.Options;

namespace KB.Infrastructure.Maps;

public sealed class OsmFallbackProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<MapsOptions> options,
    OsmRequestThrottle throttle) : IFallbackMapProvider
{
    public const string NominatimClientName = "kb-nominatim";
    public const string OsrmClientName = "kb-osrm";
    public static readonly TimeSpan MaxThrottleWait = TimeSpan.FromSeconds(1);

    private readonly MapsOptions _options = options.Value;

    public async Task<ReverseGeocodeResult?> ReverseGeocodeAsync(
        GeoPoint point,
        CancellationToken ct)
    {
        if (!await throttle.TryAcquireAsync(MaxThrottleWait, ct))
        {
            throw new ProviderException(ProviderFailureKind.RateLimited, null);
        }

        var client = httpClientFactory.CreateClient(NominatimClientName);
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"/reverse?format=jsonv2&accept-language=vi&lat={point.Lat}&lon={point.Lng}");

        using var doc = await SendNominatimAsync(client, url, ct);
        var displayName = GetString(doc.RootElement, "display_name");
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return null;
        }

        var parsedPoint = TryParseLatLon(doc.RootElement) ?? point;
        return new ReverseGeocodeResult(displayName, parsedPoint);
    }

    public async Task<GeocodeResult?> GeocodeAsync(
        string address,
        CancellationToken ct)
    {
        if (!await throttle.TryAcquireAsync(MaxThrottleWait, ct))
        {
            throw new ProviderException(ProviderFailureKind.RateLimited, null);
        }

        var client = httpClientFactory.CreateClient(NominatimClientName);
        var url = $"/search?format=jsonv2&accept-language=vi&countrycodes=vn&limit=1&q={Uri.EscapeDataString(address)}";

        using var doc = await SendNominatimAsync(client, url, ct);
        if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0)
        {
            return null;
        }

        var first = doc.RootElement[0];
        var displayName = GetString(first, "display_name") ?? address;
        var point = TryParseLatLon(first) ?? throw new ProviderException(ProviderFailureKind.Transient, 200);
        return new GeocodeResult(displayName, point);
    }

    public async Task<RouteEstimate?> RouteAsync(
        GeoPoint origin,
        GeoPoint destination,
        CancellationToken ct)
    {
        if (!await throttle.TryAcquireAsync(MaxThrottleWait, ct))
        {
            throw new ProviderException(ProviderFailureKind.RateLimited, null);
        }

        var client = httpClientFactory.CreateClient(OsrmClientName);
        // OSRM requires lng,lat order (opposite of Goong).
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"/route/v1/driving/{origin.Lng},{origin.Lat};{destination.Lng},{destination.Lat}?overview=full&geometries=polyline");

        using var doc = await SendJsonAsync(client, url, addNominatimHeaders: false, ct);
        if (!doc.RootElement.TryGetProperty("routes", out var routes)
            || routes.ValueKind != JsonValueKind.Array
            || routes.GetArrayLength() == 0)
        {
            return null;
        }

        var route = routes[0];
        if (!route.TryGetProperty("distance", out var distEl)
            || !distEl.TryGetDouble(out var distance)
            || !route.TryGetProperty("duration", out var durEl)
            || !durEl.TryGetDouble(out var duration))
        {
            throw new ProviderException(ProviderFailureKind.Transient, 200);
        }

        var polyline = GetString(route, "geometry");
        return new RouteEstimate((int)Math.Round(distance), (int)Math.Round(duration), polyline);
    }

    private Task<JsonDocument> SendNominatimAsync(HttpClient client, string url, CancellationToken ct) =>
        SendJsonAsync(client, url, addNominatimHeaders: true, ct);

    private async Task<JsonDocument> SendJsonAsync(
        HttpClient client,
        string relativeUrl,
        bool addNominatimHeaders,
        CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, relativeUrl);
        if (addNominatimHeaders)
        {
            var version = typeof(OsmFallbackProvider).Assembly.GetName().Version?.ToString() ?? "1.0.0";
            var email = string.IsNullOrWhiteSpace(_options.ContactEmail) ? "unknown@example.com" : _options.ContactEmail.Trim();
            request.Headers.TryAddWithoutValidation("User-Agent", $"EasyTravel/{version} (+mailto:{email})");
            request.Headers.TryAddWithoutValidation("Accept-Language", "vi");
        }

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, ct);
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
                throw new ProviderException(ProviderFailureKind.Transient, (int)response.StatusCode);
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

    private static GeoPoint? TryParseLatLon(JsonElement element)
    {
        var latText = GetString(element, "lat");
        var lonText = GetString(element, "lon");
        if (!double.TryParse(latText, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
            || !double.TryParse(lonText, NumberStyles.Float, CultureInfo.InvariantCulture, out var lng))
        {
            return null;
        }

        var result = GeoPoint.Create(lat, lng);
        return result.IsSuccess ? result.Value : null;
    }

    private static string? GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
}
