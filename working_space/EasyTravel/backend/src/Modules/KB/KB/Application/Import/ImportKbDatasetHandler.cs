using System.Globalization;
using KB.Domain;
using KB.Domain.Places;
using Shared.Kernel;

namespace KB.Application.Import;

public sealed class ImportKbDatasetHandler(
    IKbDatasetSource source,
    KbDatasetValidator validator,
    IKbStore store,
    TimeProvider timeProvider)
{
    public IReadOnlyList<ValidationIssue> LastIssues { get; private set; } = [];

    public async Task<Result<ImportReport>> HandleAsync(string directory, CancellationToken ct)
    {
        var dataset = await source.ReadAsync(directory, ct);
        var issues = validator.Validate(dataset, ValidationMode.Import);
        LastIssues = issues;
        if (issues.Count > 0)
        {
            return Result<ImportReport>.Failure(KbErrors.InvalidDataset);
        }

        var now = timeProvider.GetUtcNow();
        await using var tx = await store.BeginTransactionAsync(ct);

        var existingPlaces = (await store.GetAllPlacesAsync(ct))
            .ToDictionary(p => p.Slug, StringComparer.Ordinal);
        var existingNarrations = (await store.GetAllNarrationsAsync(ct))
            .ToDictionary(n => n.Slug, StringComparer.Ordinal);

        int created = 0, updated = 0, deactivated = 0, unchanged = 0;
        var seenPlaceSlugs = new HashSet<string>(StringComparer.Ordinal);
        var placeIdsBySlug = new Dictionary<string, Guid>(StringComparer.Ordinal);

        foreach (var dto in dataset.Places)
        {
            seenPlaceSlugs.Add(dto.Slug);
            var data = MapPlaceData(dto);

            if (!existingPlaces.TryGetValue(dto.Slug, out var existing))
            {
                var createdPlace = Place.Create(data, now);
                if (!createdPlace.IsSuccess)
                {
                    return Result<ImportReport>.Failure(createdPlace.Error);
                }

                store.Add(createdPlace.Value);
                placeIdsBySlug[dto.Slug] = createdPlace.Value.Id;
                created++;
            }
            else
            {
                var updateResult = existing.ApplyUpdate(data, now);
                if (!updateResult.IsSuccess)
                {
                    return Result<ImportReport>.Failure(updateResult.Error);
                }

                if (updateResult.Value)
                {
                    updated++;
                }
                else
                {
                    unchanged++;
                }

                placeIdsBySlug[dto.Slug] = existing.Id;
            }
        }

        foreach (var existing in existingPlaces.Values)
        {
            if (existing.IsActive && !seenPlaceSlugs.Contains(existing.Slug))
            {
                existing.Deactivate(now);
                deactivated++;
            }
        }

        int nCreated = 0, nUpdated = 0, nDeactivated = 0, nUnchanged = 0;
        var seenNarrationSlugs = new HashSet<string>(StringComparer.Ordinal);

        foreach (var dto in dataset.Narrations)
        {
            seenNarrationSlugs.Add(dto.Slug);
            var placeId = placeIdsBySlug[dto.PlaceSlug];
            var content = dataset.NarrationContents[dto.Slug];
            var data = MapNarrationData(dto, content);

            if (!existingNarrations.TryGetValue(dto.Slug, out var existing))
            {
                var createdNarration = Narration.Create(data, placeId, now);
                if (!createdNarration.IsSuccess)
                {
                    return Result<ImportReport>.Failure(createdNarration.Error);
                }

                store.Add(createdNarration.Value);
                nCreated++;
            }
            else
            {
                var updateResult = existing.ApplyUpdate(data, placeId, now);
                if (!updateResult.IsSuccess)
                {
                    return Result<ImportReport>.Failure(updateResult.Error);
                }

                if (updateResult.Value)
                {
                    nUpdated++;
                }
                else
                {
                    nUnchanged++;
                }
            }
        }

        foreach (var existing in existingNarrations.Values)
        {
            if (existing.IsActive && !seenNarrationSlugs.Contains(existing.Slug))
            {
                existing.Deactivate(now);
                nDeactivated++;
            }
        }

        await store.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return Result<ImportReport>.Success(new ImportReport(
            created,
            updated,
            deactivated,
            unchanged,
            nCreated,
            nUpdated,
            nDeactivated,
            nUnchanged));
    }

    private static PlaceData MapPlaceData(PlaceDto dto)
    {
        if (!PlaceEnumMapping.TryParseCategory(dto.Category, out var category))
        {
            throw new InvalidOperationException($"Validated category '{dto.Category}' could not be parsed.");
        }

        if (!PlaceEnumMapping.TryParseLocationSource(dto.LocationSource, out var locationSource))
        {
            throw new InvalidOperationException($"Validated locationSource '{dto.LocationSource}' could not be parsed.");
        }
        var openingHours = KbDatasetValidator.TryParseOpeningHours(dto.OpeningHours) ?? OpeningHours.Unknown;
        var price = dto.Price is null
            ? null
            : new PriceRange(dto.Price.MinVnd, dto.Price.MaxVnd, string.IsNullOrWhiteSpace(dto.Price.Note) ? null : dto.Price.Note.Trim());
        var sources = (dto.Sources ?? []).Select(s => new SourceRef(s.Url, s.Title)).ToArray();

        return new PlaceData(
            dto.Slug,
            dto.Name,
            dto.Aliases ?? [],
            category,
            dto.Area,
            dto.Ward,
            dto.Address,
            dto.Location!.Lat,
            dto.Location.Lng,
            locationSource,
            openingHours,
            dto.OpeningHoursNote,
            price,
            dto.TypicalVisitMinutes,
            dto.Indoor,
            dto.Description,
            dto.Tags ?? [],
            sources,
            MapVerification(dto.Verification));
    }

    private static NarrationData MapNarrationData(NarrationDto dto, string content) =>
        new(
            dto.Slug,
            dto.PlaceSlug,
            dto.Title,
            content,
            (dto.Sources ?? []).Select(s => new SourceRef(s.Url, s.Title)).ToArray(),
            MapVerification(dto.Verification));

    private static Verification MapVerification(VerificationDto? dto)
    {
        if (dto is null || !PlaceEnumMapping.TryParseVerificationStatus(dto.Status, out var status))
        {
            return new Verification(VerificationStatus.Unverified, null, null);
        }

        DateOnly? verifiedAt = null;
        if (!string.IsNullOrWhiteSpace(dto.VerifiedAt)
            && DateOnly.TryParseExact(dto.VerifiedAt, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            verifiedAt = parsed;
        }

        return new Verification(status, verifiedAt, string.IsNullOrWhiteSpace(dto.VerifiedBy) ? null : dto.VerifiedBy.Trim());
    }
}
