using KB.Application.Maps;
using KB.Domain.Maps;
using KB.Domain.Places;

namespace KB.Application.Import;

public sealed class GeocodeDatasetHandler(
    IKbDatasetSource source,
    MapService mapService)
{
    public async Task<GeocodeReport> HandleAsync(string directory, CancellationToken ct)
    {
        var dataset = await source.ReadAsync(directory, ct);
        var updated = new List<PlaceDto>(dataset.Places.Count);
        var warnings = new List<string>();
        int filled = 0, skipped = 0, failed = 0;

        foreach (var place in dataset.Places)
        {
            if (place.Location is not null)
            {
                updated.Add(place);
                skipped++;
                continue;
            }

            var result = await mapService.GeocodeAsync(place.Address, ct);
            if (!result.IsSuccess)
            {
                updated.Add(place);
                failed++;
                warnings.Add($"{place.Slug}: không tìm được toạ độ ({result.Error.Code}).");
                continue;
            }

            var loc = result.Value.Value.Location;
            if (!Place.IsInHanoiBbox(loc.Lat, loc.Lng))
            {
                updated.Add(place);
                failed++;
                warnings.Add($"{place.Slug}: kết quả toạ độ nằm ngoài khung Hà Nội.");
                continue;
            }

            var locSource = result.Value.Provider == MapProvider.Goong ? "goong" : "osm";
            updated.Add(place with
            {
                Location = new LocationDto(Math.Round(loc.Lat, 6), Math.Round(loc.Lng, 6)),
                LocationSource = locSource,
            });
            filled++;
        }

        if (filled > 0)
        {
            await source.WritePlacesAsync(directory, updated, ct);
        }

        return new GeocodeReport(filled, skipped, failed, warnings);
    }
}
