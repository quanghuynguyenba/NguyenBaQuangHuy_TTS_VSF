using System.Diagnostics;
using KB.Domain;
using KB.Domain.Maps;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Kernel;

namespace KB.Application.Maps;

public sealed partial class MapService(
    IPrimaryMapProvider primary,
    IFallbackMapProvider fallback,
    IMapCache cache,
    GoongCircuitBreaker breaker,
    IOptions<MapsOptions> options,
    ILogger<MapService> logger)
{
    public static readonly TimeSpan AutocompleteGoongTtl = TimeSpan.FromHours(24);
    public static readonly TimeSpan PlaceDetailGoongTtl = TimeSpan.FromDays(30);
    public static readonly TimeSpan ReverseGeocodeGoongTtl = TimeSpan.FromDays(7);
    public static readonly TimeSpan GeocodeGoongTtl = TimeSpan.FromDays(30);
    public static readonly TimeSpan RouteGoongTtl = TimeSpan.FromHours(6);
    public static readonly TimeSpan FallbackTtl = TimeSpan.FromHours(1);

    private readonly MapsOptions _options = options.Value;

    public async Task<MapResult<IReadOnlyList<PlacePrediction>>> AutocompleteAsync(
        string input,
        string? sessionToken,
        CancellationToken ct)
    {
        var normalized = NormalizeText(input);
        if (normalized.Length < 3)
        {
            return new MapResult<IReadOnlyList<PlacePrediction>>([], MapProvider.None);
        }

        var cacheKey = $"ac:{normalized}";
        if (cache.TryGet<IReadOnlyList<PlacePrediction>>(cacheKey, out var cached) && cached is not null)
        {
            LogCall(logger, "autocomplete", "goong", "cache_hit", null, 0);
            return new MapResult<IReadOnlyList<PlacePrediction>>(cached, MapProvider.Goong);
        }

        if (breaker.IsOpen)
        {
            LogCall(logger, "autocomplete", "none", "breaker_open", null, 0);
            return new MapResult<IReadOnlyList<PlacePrediction>>([], MapProvider.None);
        }

        var sw = Stopwatch.StartNew();
        try
        {
            var predictions = await primary.AutocompleteAsync(
                input.Trim(),
                MapsOptions.HanoiBias,
                MapsOptions.HanoiRadiusKm,
                sessionToken,
                ct);
            breaker.RecordSuccess();
            LogCall(logger, "autocomplete", "goong", "ok", 200, sw.ElapsedMilliseconds);

            if (predictions.Count > 0)
            {
                cache.Set(cacheKey, predictions, AutocompleteGoongTtl);
            }

            return new MapResult<IReadOnlyList<PlacePrediction>>(predictions, MapProvider.Goong);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (ProviderException ex)
        {
            RecordFailureAndLog(ex);
            LogCall(logger, "autocomplete", "goong", ex.Kind, ex.StatusCode, sw.ElapsedMilliseconds);
            return new MapResult<IReadOnlyList<PlacePrediction>>([], MapProvider.None);
        }
    }

    public async Task<Result<MapResult<PlaceDetail>>> GetPlaceAsync(
        string placeId,
        string? sessionToken,
        CancellationToken ct)
    {
        var trimmedId = placeId.Trim();
        var cacheKey = $"pd:{trimmedId}";
        if (cache.TryGet<PlaceDetail>(cacheKey, out var cached) && cached is not null)
        {
            LogCall(logger, "place_detail", "goong", "cache_hit", null, 0);
            return Result<MapResult<PlaceDetail>>.Success(new MapResult<PlaceDetail>(cached, MapProvider.Goong));
        }

        if (breaker.IsOpen)
        {
            LogCall(logger, "place_detail", "none", "breaker_open", null, 0);
            return Result<MapResult<PlaceDetail>>.Failure(KbErrors.MapUnavailable);
        }

        var sw = Stopwatch.StartNew();
        try
        {
            var detail = await primary.GetPlaceAsync(trimmedId, sessionToken, ct);
            breaker.RecordSuccess();
            if (detail is null)
            {
                LogCall(logger, "place_detail", "goong", "not_found", 200, sw.ElapsedMilliseconds);
                return Result<MapResult<PlaceDetail>>.Failure(KbErrors.MapPlaceNotFound);
            }

            cache.Set(cacheKey, detail, PlaceDetailGoongTtl);
            LogCall(logger, "place_detail", "goong", "ok", 200, sw.ElapsedMilliseconds);
            return Result<MapResult<PlaceDetail>>.Success(new MapResult<PlaceDetail>(detail, MapProvider.Goong));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (ProviderException ex)
        {
            RecordFailureAndLog(ex);
            LogCall(logger, "place_detail", "goong", ex.Kind, ex.StatusCode, sw.ElapsedMilliseconds);
            return ex.Kind == ProviderFailureKind.NotFound
                ? Result<MapResult<PlaceDetail>>.Failure(KbErrors.MapPlaceNotFound)
                : Result<MapResult<PlaceDetail>>.Failure(KbErrors.MapUnavailable);
        }
    }

    public async Task<Result<MapResult<ReverseGeocodeResult>>> ReverseGeocodeAsync(
        GeoPoint point,
        CancellationToken ct)
    {
        var rounded = point.Rounded(5);
        var cacheKey = $"rg:{rounded.ToInvariantString()}";
        if (cache.TryGet<MapResult<ReverseGeocodeResult>>(cacheKey, out var cached) && cached is not null)
        {
            LogCall(logger, "reverse_geocode", cached.Provider, "cache_hit", null, 0);
            return Result<MapResult<ReverseGeocodeResult>>.Success(cached);
        }

        if (!breaker.IsOpen)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                var result = await primary.ReverseGeocodeAsync(rounded, ct);
                breaker.RecordSuccess();
                if (result is not null)
                {
                    var wrapped = new MapResult<ReverseGeocodeResult>(result, MapProvider.Goong);
                    cache.Set(cacheKey, wrapped, ReverseGeocodeGoongTtl);
                    LogCall(logger, "reverse_geocode", "goong", "ok", 200, sw.ElapsedMilliseconds);
                    return Result<MapResult<ReverseGeocodeResult>>.Success(wrapped);
                }

                LogCall(logger, "reverse_geocode", "goong", "empty", 200, sw.ElapsedMilliseconds);
                if (!_options.FallbackEnabled)
                {
                    return Result<MapResult<ReverseGeocodeResult>>.Failure(KbErrors.MapPlaceNotFound);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (ProviderException ex)
            {
                RecordFailureAndLog(ex);
                LogCall(logger, "reverse_geocode", "goong", ex.Kind, ex.StatusCode, sw.ElapsedMilliseconds);
            }
        }

        if (!_options.FallbackEnabled)
        {
            return Result<MapResult<ReverseGeocodeResult>>.Failure(KbErrors.MapUnavailable);
        }

        var fbSw = Stopwatch.StartNew();
        try
        {
            var fbResult = await fallback.ReverseGeocodeAsync(rounded, ct);
            if (fbResult is null)
            {
                LogCall(logger, "reverse_geocode", "osm", "empty", 200, fbSw.ElapsedMilliseconds);
                return Result<MapResult<ReverseGeocodeResult>>.Failure(KbErrors.MapPlaceNotFound);
            }

            var wrapped = new MapResult<ReverseGeocodeResult>(fbResult, MapProvider.Osm);
            cache.Set(cacheKey, wrapped, FallbackTtl);
            LogCall(logger, "reverse_geocode", "osm", "ok", 200, fbSw.ElapsedMilliseconds);
            return Result<MapResult<ReverseGeocodeResult>>.Success(wrapped);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (ProviderException ex)
        {
            LogCall(logger, "reverse_geocode", "osm", ex.Kind, ex.StatusCode, fbSw.ElapsedMilliseconds);
            return Result<MapResult<ReverseGeocodeResult>>.Failure(KbErrors.MapUnavailable);
        }
    }

    public async Task<Result<MapResult<GeocodeResult>>> GeocodeAsync(
        string address,
        CancellationToken ct)
    {
        var normalized = NormalizeText(address);
        if (string.IsNullOrEmpty(normalized))
        {
            return Result<MapResult<GeocodeResult>>.Failure(KbErrors.InvalidInput);
        }

        var cacheKey = $"gc:{normalized}";
        if (cache.TryGet<MapResult<GeocodeResult>>(cacheKey, out var cached) && cached is not null)
        {
            LogCall(logger, "geocode", cached.Provider, "cache_hit", null, 0);
            return Result<MapResult<GeocodeResult>>.Success(cached);
        }

        if (!breaker.IsOpen)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                var result = await primary.GeocodeAsync(address.Trim(), ct);
                breaker.RecordSuccess();
                if (result is not null)
                {
                    var wrapped = new MapResult<GeocodeResult>(result, MapProvider.Goong);
                    cache.Set(cacheKey, wrapped, GeocodeGoongTtl);
                    LogCall(logger, "geocode", "goong", "ok", 200, sw.ElapsedMilliseconds);
                    return Result<MapResult<GeocodeResult>>.Success(wrapped);
                }

                LogCall(logger, "geocode", "goong", "empty", 200, sw.ElapsedMilliseconds);
                if (!_options.FallbackEnabled)
                {
                    return Result<MapResult<GeocodeResult>>.Failure(KbErrors.MapPlaceNotFound);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (ProviderException ex)
            {
                RecordFailureAndLog(ex);
                LogCall(logger, "geocode", "goong", ex.Kind, ex.StatusCode, sw.ElapsedMilliseconds);
            }
        }

        if (!_options.FallbackEnabled)
        {
            return Result<MapResult<GeocodeResult>>.Failure(KbErrors.MapUnavailable);
        }

        var fbSw = Stopwatch.StartNew();
        try
        {
            var fbResult = await fallback.GeocodeAsync(address.Trim(), ct);
            if (fbResult is null)
            {
                LogCall(logger, "geocode", "osm", "empty", 200, fbSw.ElapsedMilliseconds);
                return Result<MapResult<GeocodeResult>>.Failure(KbErrors.MapPlaceNotFound);
            }

            var wrapped = new MapResult<GeocodeResult>(fbResult, MapProvider.Osm);
            cache.Set(cacheKey, wrapped, FallbackTtl);
            LogCall(logger, "geocode", "osm", "ok", 200, fbSw.ElapsedMilliseconds);
            return Result<MapResult<GeocodeResult>>.Success(wrapped);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (ProviderException ex)
        {
            LogCall(logger, "geocode", "osm", ex.Kind, ex.StatusCode, fbSw.ElapsedMilliseconds);
            return Result<MapResult<GeocodeResult>>.Failure(KbErrors.MapUnavailable);
        }
    }

    public async Task<Result<MapResult<RouteEstimate>>> EstimateRouteAsync(
        GeoPoint origin,
        GeoPoint destination,
        TravelMode mode,
        CancellationToken ct)
    {
        var o = origin.Rounded(5);
        var d = destination.Rounded(5);
        var cacheKey = $"rt:{o.ToInvariantString()}|{d.ToInvariantString()}|{mode.ToApiValue()}";
        if (cache.TryGet<MapResult<RouteEstimate>>(cacheKey, out var cached) && cached is not null)
        {
            LogCall(logger, "route", cached.Provider, "cache_hit", null, 0);
            return Result<MapResult<RouteEstimate>>.Success(cached);
        }

        if (!breaker.IsOpen)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                var result = await primary.RouteAsync(o, d, mode, ct);
                breaker.RecordSuccess();
                if (result is not null)
                {
                    var wrapped = new MapResult<RouteEstimate>(result, MapProvider.Goong);
                    cache.Set(cacheKey, wrapped, RouteGoongTtl);
                    LogCall(logger, "route", "goong", "ok", 200, sw.ElapsedMilliseconds);
                    return Result<MapResult<RouteEstimate>>.Success(wrapped);
                }

                LogCall(logger, "route", "goong", "empty", 200, sw.ElapsedMilliseconds);
                if (!_options.FallbackEnabled)
                {
                    return Result<MapResult<RouteEstimate>>.Failure(KbErrors.MapPlaceNotFound);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (ProviderException ex)
            {
                RecordFailureAndLog(ex);
                LogCall(logger, "route", "goong", ex.Kind, ex.StatusCode, sw.ElapsedMilliseconds);
            }
        }

        if (!_options.FallbackEnabled)
        {
            return Result<MapResult<RouteEstimate>>.Failure(KbErrors.MapUnavailable);
        }

        var fbSw = Stopwatch.StartNew();
        try
        {
            var fbResult = await fallback.RouteAsync(o, d, ct);
            if (fbResult is null)
            {
                LogCall(logger, "route", "osm", "empty", 200, fbSw.ElapsedMilliseconds);
                return Result<MapResult<RouteEstimate>>.Failure(KbErrors.MapPlaceNotFound);
            }

            var wrapped = new MapResult<RouteEstimate>(fbResult, MapProvider.Osm);
            cache.Set(cacheKey, wrapped, FallbackTtl);
            LogCall(logger, "route", "osm", "ok", 200, fbSw.ElapsedMilliseconds);
            return Result<MapResult<RouteEstimate>>.Success(wrapped);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (ProviderException ex)
        {
            LogCall(logger, "route", "osm", ex.Kind, ex.StatusCode, fbSw.ElapsedMilliseconds);
            return Result<MapResult<RouteEstimate>>.Failure(KbErrors.MapUnavailable);
        }
    }

    internal static string NormalizeText(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var parts = value.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts).ToLowerInvariant();
    }

    private void RecordFailureAndLog(ProviderException ex)
    {
        var openedReason = breaker.RecordFailure(ex.Kind);
        if (openedReason is not null)
        {
            LogCircuitOpened(logger, openedReason);
        }
    }

    private static void LogCall(
        ILogger logger,
        string operation,
        MapProvider provider,
        string outcome,
        int? statusCode,
        long durationMs)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            var providerName = provider.ToApiValue();
            LogCallCore(logger, operation, providerName, outcome, statusCode, durationMs);
        }
    }

    private static void LogCall(
        ILogger logger,
        string operation,
        string provider,
        ProviderFailureKind outcome,
        int? statusCode,
        long durationMs)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            var outcomeName = outcome.ToString();
            LogCallCore(logger, operation, provider, outcomeName, statusCode, durationMs);
        }
    }

    private static void LogCall(
        ILogger logger,
        string operation,
        string provider,
        string outcome,
        int? statusCode,
        long durationMs)
    {
        LogCallCore(logger, operation, provider, outcome, statusCode, durationMs);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "maps call operation={Operation} provider={Provider} outcome={Outcome} statusCode={StatusCode} durationMs={DurationMs}")]
    private static partial void LogCallCore(
        ILogger logger,
        string operation,
        string provider,
        string outcome,
        int? statusCode,
        long durationMs);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "maps circuit opened reason={Reason}")]
    private static partial void LogCircuitOpened(ILogger logger, string reason);
}
