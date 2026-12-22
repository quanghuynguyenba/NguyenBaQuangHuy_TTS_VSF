using KB.Domain.Places;
using Xunit;

namespace KB.Tests.Places;

public sealed class OpeningHoursTests
{
    private static Dictionary<DayOfWeek, IReadOnlyList<TimeRange>> EmptyWeek() =>
        Enum.GetValues<DayOfWeek>().ToDictionary(d => d, _ => (IReadOnlyList<TimeRange>)[]);

    [Fact]
    public void IsOpenAt_respects_split_shifts_and_exclusive_closing()
    {
        var week = EmptyWeek();
        week[DayOfWeek.Monday] = [TimeRange.Parse("08:00-11:30").Value, TimeRange.Parse("13:30-17:00").Value];
        var hours = OpeningHours.Create(week).Value;

        Assert.True(hours.IsOpenAt(DayOfWeek.Monday, new TimeOnly(8, 0)));
        Assert.False(hours.IsOpenAt(DayOfWeek.Monday, new TimeOnly(12, 0)));
        Assert.True(hours.IsOpenAt(DayOfWeek.Monday, new TimeOnly(13, 30)));
        Assert.False(hours.IsOpenAt(DayOfWeek.Monday, new TimeOnly(17, 0)));
    }

    [Fact]
    public void Overnight_range_carries_into_next_day()
    {
        var week = EmptyWeek();
        week[DayOfWeek.Friday] = [TimeRange.Parse("18:00-02:00").Value];
        var hours = OpeningHours.Create(week).Value;

        Assert.True(hours.IsOpenAt(DayOfWeek.Friday, new TimeOnly(23, 0)));
        Assert.True(hours.IsOpenAt(DayOfWeek.Saturday, new TimeOnly(1, 0)));
        Assert.False(hours.IsOpenAt(DayOfWeek.Saturday, new TimeOnly(2, 0)));
    }

    [Fact]
    public void Unknown_returns_null()
    {
        Assert.False(OpeningHours.Unknown.IsKnown);
        Assert.Null(OpeningHours.Unknown.IsOpenAt(DayOfWeek.Monday, new TimeOnly(10, 0)));
    }

    [Fact]
    public void Empty_day_is_closed()
    {
        var hours = OpeningHours.Create(EmptyWeek()).Value;

        Assert.True(hours.IsKnown);
        Assert.False(hours.IsOpenAt(DayOfWeek.Monday, new TimeOnly(10, 0)));
    }

    [Fact]
    public void Create_rejects_overlapping_ranges()
    {
        var week = EmptyWeek();
        week[DayOfWeek.Monday] = [TimeRange.Parse("08:00-12:00").Value, TimeRange.Parse("11:30-17:00").Value];

        Assert.False(OpeningHours.Create(week).IsSuccess);
    }

    [Theory]
    [InlineData("8:00-17:00")]
    [InlineData("24:00-25:00")]
    [InlineData("08:00-08:00")]
    public void TimeRange_parse_rejects_bad_format(string value)
    {
        Assert.False(TimeRange.Parse(value).IsSuccess);
    }

    [Fact]
    public void PriceRange_rejects_min_greater_than_max()
    {
        Assert.False(PriceRange.Create(100_000, 50_000).IsSuccess);
        Assert.True(PriceRange.Create(0, 50_000, "test").IsSuccess);
    }

    [Fact]
    public void CountWords_ignores_markdown_symbols()
    {
        var count = Narration.CountWords("## Tiêu đề **đậm** *nghiêng* > trích dẫn");
        Assert.Equal(6, count);
    }
}
