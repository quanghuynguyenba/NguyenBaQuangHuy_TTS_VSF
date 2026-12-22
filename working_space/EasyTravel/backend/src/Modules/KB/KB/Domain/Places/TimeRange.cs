using System.Globalization;
using System.Text.RegularExpressions;
using Shared.Kernel;

namespace KB.Domain.Places;

public sealed partial record TimeRange(TimeOnly Start, TimeOnly End)
{
    public bool IsOvernight => End < Start;

    public static Result<TimeRange> Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<TimeRange>.Failure(KbErrors.InvalidDataset);
        }

        var match = RangeRegex().Match(value.Trim());
        if (!match.Success)
        {
            return Result<TimeRange>.Failure(KbErrors.InvalidDataset);
        }

        if (!TimeOnly.TryParseExact(match.Groups[1].Value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start)
            || !TimeOnly.TryParseExact(match.Groups[2].Value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var end))
        {
            return Result<TimeRange>.Failure(KbErrors.InvalidDataset);
        }

        if (start == end)
        {
            return Result<TimeRange>.Failure(KbErrors.InvalidDataset);
        }

        return Result<TimeRange>.Success(new TimeRange(start, end));
    }

    public override string ToString() =>
        $"{Start.ToString("HH:mm", CultureInfo.InvariantCulture)}-{End.ToString("HH:mm", CultureInfo.InvariantCulture)}";

    [GeneratedRegex(@"^(\d{2}:\d{2})-(\d{2}:\d{2})$")]
    private static partial Regex RangeRegex();
}
