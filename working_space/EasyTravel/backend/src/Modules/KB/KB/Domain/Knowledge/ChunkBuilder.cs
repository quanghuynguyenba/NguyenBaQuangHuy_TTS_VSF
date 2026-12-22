using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using KB.Domain.Places;

namespace KB.Domain.Knowledge;

public static class ChunkBuilder
{
    public const int MaxChunkChars = 4000;

    private static readonly (DayOfWeek Day, string Label)[] OrderedDays =
    [
        (DayOfWeek.Monday, "T2"),
        (DayOfWeek.Tuesday, "T3"),
        (DayOfWeek.Wednesday, "T4"),
        (DayOfWeek.Thursday, "T5"),
        (DayOfWeek.Friday, "T6"),
        (DayOfWeek.Saturday, "T7"),
        (DayOfWeek.Sunday, "CN"),
    ];

    public static KnowledgeChunkDraft ForPlace(Place place)
    {
        var sb = new StringBuilder();
        sb.Append(place.Name);
        if (place.Aliases.Length > 0)
        {
            sb.Append(" (").Append(string.Join(", ", place.Aliases)).Append(')');
        }

        sb.Append(" — ").Append(CategoryLabel(place.Category)).Append(", khu vực ").Append(place.Area).AppendLine(".");
        sb.Append("Địa chỉ: ").Append(place.Address).AppendLine(".");

        sb.Append("Giờ mở cửa: ").Append(FormatOpeningHours(place.OpeningHours));
        if (!string.IsNullOrWhiteSpace(place.OpeningHoursNote))
        {
            sb.Append("; ").Append(place.OpeningHoursNote.Trim());
        }

        sb.AppendLine(".");

        sb.Append("Giá: ").Append(FormatPrice(place.Price));
        if (!string.IsNullOrWhiteSpace(place.Price?.Note))
        {
            sb.Append("; ").Append(place.Price.Note.Trim());
        }

        sb.AppendLine(".");

        sb.Append("Thời gian tham quan gợi ý: ");
        sb.Append(place.TypicalVisitMinutes.HasValue
            ? $"{place.TypicalVisitMinutes.Value} phút"
            : "chưa có thông tin");
        sb.Append('.');

        if (place.Indoor.HasValue)
        {
            sb.Append(' ').Append(place.Indoor.Value ? "Trong nhà." : "Ngoài trời.");
        }

        sb.AppendLine();
        sb.AppendLine(place.Description.Trim());

        if (place.Tags.Length > 0)
        {
            sb.Append("Từ khoá: ").Append(string.Join(", ", place.Tags)).Append('.');
        }

        var content = Truncate(sb.ToString().Trim());
        return new KnowledgeChunkDraft(ChunkSourceType.Place, place.Id, place.Id, content, HashUtf8(content));
    }

    public static KnowledgeChunkDraft ForNarration(Narration narration, Place place)
    {
        var content = Truncate($"{place.Name} — {narration.Title}\n{narration.Content}".Trim());
        return new KnowledgeChunkDraft(ChunkSourceType.Narration, narration.Id, place.Id, content, HashUtf8(content));
    }

    public static string CategoryLabel(PlaceCategory category) => category switch
    {
        PlaceCategory.HistoricSite => "Di tích lịch sử",
        PlaceCategory.ReligiousSite => "Đền chùa",
        PlaceCategory.Museum => "Bảo tàng",
        PlaceCategory.NaturePark => "Hồ, công viên",
        PlaceCategory.Food => "Ẩm thực",
        PlaceCategory.Cafe => "Cà phê",
        PlaceCategory.MarketShopping => "Chợ, mua sắm",
        PlaceCategory.Entertainment => "Giải trí",
        PlaceCategory.Neighborhood => "Khu phố",
        _ => "Địa điểm",
    };

    public static string FormatOpeningHours(OpeningHours? hours)
    {
        if (hours is null || !hours.IsKnown)
        {
            return "chưa có thông tin";
        }

        var dayTexts = OrderedDays
            .Select(d => (d.Label, Text: hours.Week.TryGetValue(d.Day, out var ranges) && ranges.Count > 0
                ? string.Join(", ", ranges.Select(r => $"{r.Start.ToString("HH:mm", CultureInfo.InvariantCulture)}–{r.End.ToString("HH:mm", CultureInfo.InvariantCulture)}"))
                : "nghỉ"))
            .ToArray();

        var groups = new List<string>();
        var i = 0;
        while (i < dayTexts.Length)
        {
            var j = i;
            while (j + 1 < dayTexts.Length && string.Equals(dayTexts[j + 1].Text, dayTexts[i].Text, StringComparison.Ordinal))
            {
                j++;
            }

            var dayRange = i == j ? dayTexts[i].Label : $"{dayTexts[i].Label}–{dayTexts[j].Label}";
            groups.Add($"{dayRange} {dayTexts[i].Text}");
            i = j + 1;
        }

        return string.Join("; ", groups);
    }

    private static string FormatPrice(PriceRange? price)
    {
        if (price is null)
        {
            return "chưa có thông tin";
        }

        if (price.MinVnd == 0 && price.MaxVnd == 0)
        {
            return "miễn phí";
        }

        var vi = CultureInfo.GetCultureInfo("vi-VN");
        return $"từ {price.MinVnd.ToString("N0", vi)} ₫ đến {price.MaxVnd.ToString("N0", vi)} ₫";
    }

    private static string Truncate(string text) =>
        text.Length <= MaxChunkChars ? text : text[..MaxChunkChars];

    private static string HashUtf8(string content) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
}
