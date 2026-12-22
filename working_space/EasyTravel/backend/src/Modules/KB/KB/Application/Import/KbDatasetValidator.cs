using System.Globalization;
using KB.Domain.Places;

namespace KB.Application.Import;

public sealed class KbDatasetValidator(TimeProvider? timeProvider = null)
{
    private static readonly (string Key, DayOfWeek Day)[] DayKeys =
    [
        ("mon", DayOfWeek.Monday),
        ("tue", DayOfWeek.Tuesday),
        ("wed", DayOfWeek.Wednesday),
        ("thu", DayOfWeek.Thursday),
        ("fri", DayOfWeek.Friday),
        ("sat", DayOfWeek.Saturday),
        ("sun", DayOfWeek.Sunday),
    ];

    public IReadOnlyList<ValidationIssue> Validate(KbDataset dataset, ValidationMode mode)
    {
        var issues = new List<ValidationIssue>(dataset.ReadIssues);
        var today = DateOnly.FromDateTime((timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime);

        var placeSlugs = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < dataset.Places.Count; i++)
        {
            var p = dataset.Places[i];
            var prefix = $"places[{i}]";

            if (!Place.IsValidSlug(p.Slug))
            {
                issues.Add(new($"{prefix}.slug", $"\"{p.Slug}\" phải là kebab-case (≤ 100 ký tự)."));
            }
            else if (!placeSlugs.Add(p.Slug))
            {
                issues.Add(new($"{prefix}.slug", $"Slug \"{p.Slug}\" bị trùng."));
            }

            if (string.IsNullOrWhiteSpace(p.Name) || p.Name.Trim().Length is < 2 or > 200)
            {
                issues.Add(new($"{prefix}.name", "Tên phải từ 2 đến 200 ký tự."));
            }

            if (p.Aliases is not null)
            {
                for (var j = 0; j < p.Aliases.Count; j++)
                {
                    var alias = p.Aliases[j];
                    if (string.IsNullOrWhiteSpace(alias) || alias.Trim().Length is < 2 or > 100)
                    {
                        issues.Add(new($"{prefix}.aliases[{j}]", "Alias phải từ 2 đến 100 ký tự."));
                    }
                    else if (string.Equals(alias.Trim(), p.Name?.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        issues.Add(new($"{prefix}.aliases[{j}]", "Alias không được trùng với tên chính."));
                    }
                }
            }

            if (!PlaceEnumMapping.TryParseCategory(p.Category, out _))
            {
                issues.Add(new($"{prefix}.category", $"Category \"{p.Category}\" không hợp lệ."));
            }

            if (string.IsNullOrWhiteSpace(p.Area) || !HanoiAreas.All.Contains(p.Area))
            {
                issues.Add(new($"{prefix}.area", $"Khu vực \"{p.Area}\" không thuộc danh sách HanoiAreas."));
            }

            if (p.Ward is { Length: > 100 })
            {
                issues.Add(new($"{prefix}.ward", "Ward không được vượt quá 100 ký tự."));
            }

            if (string.IsNullOrWhiteSpace(p.Address) || p.Address.Trim().Length is < 5 or > 300)
            {
                issues.Add(new($"{prefix}.address", "Địa chỉ phải từ 5 đến 300 ký tự."));
            }

            if (p.Location is null)
            {
                if (mode == ValidationMode.Import)
                {
                    issues.Add(new($"{prefix}.location", "Thiếu toạ độ — hãy chạy `KbCli geocode` trước."));
                }
            }
            else
            {
                if (!Place.IsInHanoiBbox(p.Location.Lat, p.Location.Lng))
                {
                    issues.Add(new($"{prefix}.location", $"Toạ độ ({p.Location.Lat}, {p.Location.Lng}) ngoài khung Hà Nội."));
                }

                if (!PlaceEnumMapping.TryParseLocationSource(p.LocationSource, out _))
                {
                    issues.Add(new($"{prefix}.locationSource", $"locationSource \"{p.LocationSource}\" phải là manual, goong hoặc osm."));
                }
            }

            ValidateOpeningHours(p.OpeningHours, $"{prefix}.openingHours", issues);

            if (p.OpeningHoursNote is { Length: > 300 })
            {
                issues.Add(new($"{prefix}.openingHoursNote", "Ghi chú giờ mở cửa ≤ 300 ký tự."));
            }

            if (p.Price is not null)
            {
                if (p.Price.MinVnd < 0 || p.Price.MaxVnd < p.Price.MinVnd || p.Price.MaxVnd > PriceRange.MaxAllowedVnd)
                {
                    issues.Add(new($"{prefix}.price", "Giá phải thoả 0 ≤ minVnd ≤ maxVnd ≤ 50.000.000."));
                }

                if (p.Price.Note is { Length: > 200 })
                {
                    issues.Add(new($"{prefix}.price.note", "Ghi chú giá ≤ 200 ký tự."));
                }
            }

            if (p.TypicalVisitMinutes is < 10 or > 480)
            {
                issues.Add(new($"{prefix}.typicalVisitMinutes", "Thời gian tham quan phải từ 10 đến 480 phút."));
            }

            if (string.IsNullOrWhiteSpace(p.Description) || p.Description.Trim().Length is < 20 or > 2000)
            {
                issues.Add(new($"{prefix}.description", "Mô tả phải từ 20 đến 2000 ký tự."));
            }

            if (p.Tags is not null)
            {
                if (p.Tags.Count > 15)
                {
                    issues.Add(new($"{prefix}.tags", "Tối đa 15 tags."));
                }

                for (var j = 0; j < p.Tags.Count; j++)
                {
                    if (string.IsNullOrWhiteSpace(p.Tags[j]) || p.Tags[j].Trim().Length > 40)
                    {
                        issues.Add(new($"{prefix}.tags[{j}]", "Mỗi tag từ 1 đến 40 ký tự."));
                    }
                }
            }

            ValidateSources(p.Sources, $"{prefix}.sources", issues);
            ValidateVerification(p.Verification, $"{prefix}.verification", today, issues);
        }

        var narrationSlugs = new HashSet<string>(StringComparer.Ordinal);
        var narrationPlaceSlugs = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < dataset.Narrations.Count; i++)
        {
            var n = dataset.Narrations[i];
            var prefix = $"narrations[{i}]";

            if (!Place.IsValidSlug(n.Slug))
            {
                issues.Add(new($"{prefix}.slug", $"\"{n.Slug}\" phải là kebab-case (≤ 100 ký tự)."));
            }
            else if (!narrationSlugs.Add(n.Slug))
            {
                issues.Add(new($"{prefix}.slug", $"Slug \"{n.Slug}\" bị trùng."));
            }

            if (string.IsNullOrWhiteSpace(n.PlaceSlug) || !placeSlugs.Contains(n.PlaceSlug))
            {
                issues.Add(new($"{prefix}.placeSlug", $"placeSlug \"{n.PlaceSlug}\" không tồn tại trong places.json."));
            }
            else if (!narrationPlaceSlugs.Add(n.PlaceSlug))
            {
                issues.Add(new($"{prefix}.placeSlug", $"Địa điểm \"{n.PlaceSlug}\" đã có bài thuyết minh khác."));
            }

            if (string.IsNullOrWhiteSpace(n.Title) || n.Title.Trim().Length is < 5 or > 200)
            {
                issues.Add(new($"{prefix}.title", "Tiêu đề phải từ 5 đến 200 ký tự."));
            }

            if (string.IsNullOrWhiteSpace(n.ContentFile) || !dataset.NarrationContents.TryGetValue(n.Slug, out var content))
            {
                issues.Add(new($"{prefix}.contentFile", $"Không đọc được nội dung file \"{n.ContentFile}\"."));
            }
            else
            {
                var trimmed = content.Trim();
                if (trimmed.Length > Narration.MaxContentLength)
                {
                    issues.Add(new($"{prefix}.contentFile", $"Nội dung vượt quá {Narration.MaxContentLength} ký tự."));
                }

                var words = Narration.CountWords(trimmed);
                if (words is < Narration.MinWords or > Narration.MaxWords)
                {
                    issues.Add(new($"{prefix}.contentFile", $"Số từ phải từ {Narration.MinWords} đến {Narration.MaxWords} (hiện tại: {words})."));
                }
            }

            ValidateSources(n.Sources, $"{prefix}.sources", issues);
            ValidateVerification(n.Verification, $"{prefix}.verification", today, issues);
        }

        return issues;
    }

    public static OpeningHours? TryParseOpeningHours(Dictionary<string, IReadOnlyList<string>>? raw)
    {
        if (raw is null)
        {
            return OpeningHours.Unknown;
        }

        var week = new Dictionary<DayOfWeek, IReadOnlyList<TimeRange>>();
        foreach (var (key, day) in DayKeys)
        {
            if (!raw.TryGetValue(key, out var list) || list is null)
            {
                return null;
            }

            var ranges = new List<TimeRange>(list.Count);
            foreach (var item in list)
            {
                var parsed = TimeRange.Parse(item);
                if (!parsed.IsSuccess)
                {
                    return null;
                }

                ranges.Add(parsed.Value);
            }

            week[day] = ranges;
        }

        var result = OpeningHours.Create(week);
        return result.IsSuccess ? result.Value : null;
    }

    private static void ValidateOpeningHours(
        Dictionary<string, IReadOnlyList<string>>? raw,
        string path,
        List<ValidationIssue> issues)
    {
        if (raw is null)
        {
            return;
        }

        var week = new Dictionary<DayOfWeek, IReadOnlyList<TimeRange>>();
        var allDaysValid = true;
        foreach (var (key, day) in DayKeys)
        {
            if (!raw.TryGetValue(key, out var list) || list is null)
            {
                issues.Add(new($"{path}.{key}", $"Thiếu khoá ngày \"{key}\"."));
                allDaysValid = false;
                continue;
            }

            var ranges = new List<TimeRange>(list.Count);
            for (var k = 0; k < list.Count; k++)
            {
                var parsed = TimeRange.Parse(list[k]);
                if (!parsed.IsSuccess)
                {
                    issues.Add(new($"{path}.{key}[{k}]", $"\"{list[k]}\" sai định dạng HH:mm-HH:mm."));
                    allDaysValid = false;
                }
                else
                {
                    ranges.Add(parsed.Value);
                }
            }

            week[day] = ranges;
        }

        if (allDaysValid)
        {
            var result = OpeningHours.Create(week);
            if (!result.IsSuccess)
            {
                issues.Add(new(path, "Các khoảng giờ mở cửa trong cùng ngày bị chồng lấn."));
            }
        }
    }

    private static void ValidateSources(
        IReadOnlyList<SourceRefDto>? sources,
        string path,
        List<ValidationIssue> issues)
    {
        if (sources is null || sources.Count is < 1 or > 10)
        {
            issues.Add(new(path, "Phải có từ 1 đến 10 nguồn tham khảo."));
            return;
        }

        for (var i = 0; i < sources.Count; i++)
        {
            var s = sources[i];
            if (!Place.IsValidHttpsUrl(s.Url))
            {
                issues.Add(new($"{path}[{i}].url", "URL nguồn phải là địa chỉ tuyệt đối https://."));
            }

            if (string.IsNullOrWhiteSpace(s.Title) || s.Title.Length > 200)
            {
                issues.Add(new($"{path}[{i}].title", "Tiêu đề nguồn từ 1 đến 200 ký tự."));
            }
        }
    }

    private static void ValidateVerification(
        VerificationDto? verification,
        string path,
        DateOnly today,
        List<ValidationIssue> issues)
    {
        if (verification is null || !PlaceEnumMapping.TryParseVerificationStatus(verification.Status, out var status))
        {
            issues.Add(new($"{path}.status", "Trạng thái xác minh phải là \"verified\" hoặc \"unverified\"."));
            return;
        }

        if (status == VerificationStatus.Verified)
        {
            if (string.IsNullOrWhiteSpace(verification.VerifiedAt)
                || !DateOnly.TryParseExact(verification.VerifiedAt, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                issues.Add(new($"{path}.verifiedAt", "Trạng thái verified bắt buộc có verifiedAt (yyyy-MM-dd)."));
            }
            else if (date > today)
            {
                issues.Add(new($"{path}.verifiedAt", "verifiedAt không được ở tương lai."));
            }

            if (string.IsNullOrWhiteSpace(verification.VerifiedBy) || verification.VerifiedBy.Length > 100)
            {
                issues.Add(new($"{path}.verifiedBy", "Trạng thái verified bắt buộc có verifiedBy (≤ 100 ký tự)."));
            }
        }
    }
}
