using Shared.Kernel;

namespace KB.Domain.Places;

public sealed class OpeningHours
{
    private readonly Dictionary<DayOfWeek, IReadOnlyList<TimeRange>> _week;

    private OpeningHours(bool isKnown, Dictionary<DayOfWeek, IReadOnlyList<TimeRange>> week)
    {
        IsKnown = isKnown;
        _week = week;
    }

    public static OpeningHours Unknown { get; } = new(false, []);

    public bool IsKnown { get; }

    public IReadOnlyDictionary<DayOfWeek, IReadOnlyList<TimeRange>> Week => _week;

    public static Result<OpeningHours> Create(IReadOnlyDictionary<DayOfWeek, IReadOnlyList<TimeRange>> week)
    {
        var normalized = new Dictionary<DayOfWeek, IReadOnlyList<TimeRange>>();
        foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
        {
            if (!week.TryGetValue(day, out var ranges) || ranges is null)
            {
                return Result<OpeningHours>.Failure(KbErrors.InvalidDataset);
            }

            if (HasOverlap(ranges))
            {
                return Result<OpeningHours>.Failure(KbErrors.InvalidDataset);
            }

            normalized[day] = ranges.OrderBy(r => r.Start).ToArray();
        }

        return Result<OpeningHours>.Success(new OpeningHours(true, normalized));
    }

    public bool? IsOpenAt(DayOfWeek day, TimeOnly time)
    {
        if (!IsKnown)
        {
            return null;
        }

        if (_week.TryGetValue(day, out var todayRanges))
        {
            foreach (var range in todayRanges)
            {
                if (!range.IsOvernight)
                {
                    if (time >= range.Start && time < range.End)
                    {
                        return true;
                    }
                }
                else if (time >= range.Start)
                {
                    return true;
                }
            }
        }

        var prevDay = (DayOfWeek)(((int)day + 6) % 7);
        if (_week.TryGetValue(prevDay, out var prevRanges))
        {
            foreach (var range in prevRanges)
            {
                if (range.IsOvernight && time < range.End)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool HasOverlap(IReadOnlyList<TimeRange> ranges)
    {
        if (ranges.Count <= 1)
        {
            return false;
        }

        var intervals = new List<(int Start, int End)>();
        foreach (var range in ranges)
        {
            var start = range.Start.Hour * 60 + range.Start.Minute;
            var end = range.End.Hour * 60 + range.End.Minute;
            if (!range.IsOvernight)
            {
                intervals.Add((start, end));
            }
            else
            {
                intervals.Add((start, 24 * 60));
            }
        }

        var sorted = intervals.OrderBy(i => i.Start).ToArray();
        for (var i = 1; i < sorted.Length; i++)
        {
            if (sorted[i].Start < sorted[i - 1].End)
            {
                return true;
            }
        }

        return false;
    }
}
