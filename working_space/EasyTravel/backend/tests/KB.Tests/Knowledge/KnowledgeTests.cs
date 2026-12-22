using KB.Application.Knowledge;
using KB.Domain.Knowledge;
using KB.Domain.Places;
using KB.Infrastructure.Knowledge;
using Xunit;

namespace KB.Tests.Knowledge;

public sealed class KnowledgeTests
{
    [Fact]
    public void NameMatcher_normalizes_diacritics_and_ignores_short_terms()
    {
        Assert.Equal("ho guom ha noi", NameMatcher.Normalize("Hồ Gươm, Hà Nội!"));
        Assert.Equal("den ngoc son", NameMatcher.Normalize("Đền Ngọc Sơn"));

        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var places = new (Guid, string, IReadOnlyList<string>)[]
        {
            (id1, "Văn Miếu – Quốc Tử Giám", ["Văn Miếu"]),
            (id2, "Hồ Hoàn Kiếm", ["HK"]),
        };

        Assert.Equal([id1], NameMatcher.FindPlaceIds("van mieu mo cua may gio", places));
        Assert.Empty(NameMatcher.FindPlaceIds("di hk choi", places));
    }

    [Fact]
    public void EmbeddingVector_rejects_wrong_dimensions_and_nan()
    {
        Assert.False(EmbeddingVector.Create([1f, 2f], 3).IsSuccess);
        Assert.False(EmbeddingVector.Create([1f, float.NaN, 3f], 3).IsSuccess);
        Assert.True(EmbeddingVector.Create([1f, 2f, 3f], 3).IsSuccess);
    }

    [Fact]
    public void FakeEmbeddingProvider_is_deterministic_and_shares_tokens()
    {
        var a1 = FakeEmbeddingProvider.Embed("Văn Miếu Hà Nội");
        var a2 = FakeEmbeddingProvider.Embed("Văn Miếu Hà Nội");
        var b = FakeEmbeddingProvider.Embed("Văn Miếu mở cửa");
        var c = FakeEmbeddingProvider.Embed("Biển Phú Quốc");

        Assert.Equal(EmbeddingOptions.Dimensions, a1.Values.Count);
        Assert.Equal(a1.Values, a2.Values);
        Assert.True(Cosine(a1, b) > Cosine(a1, c));
    }

    [Fact]
    public void ChunkBuilder_groups_consecutive_days_and_handles_unknown()
    {
        var week = Enum.GetValues<DayOfWeek>().ToDictionary(d => d, _ => (IReadOnlyList<TimeRange>)[]);
        var range = TimeRange.Parse("08:00-17:00").Value;
        foreach (var d in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            week[d] = [range];
        }

        var summary = ChunkBuilder.FormatOpeningHours(OpeningHours.Create(week).Value);
        Assert.Equal("T2–T6 08:00–17:00; T7–CN nghỉ", summary);
        Assert.Equal("chưa có thông tin", ChunkBuilder.FormatOpeningHours(OpeningHours.Unknown));
        Assert.Equal("chưa có thông tin", ChunkBuilder.FormatOpeningHours(null));
    }

    private static double Cosine(EmbeddingVector a, EmbeddingVector b)
    {
        double dot = 0;
        for (var i = 0; i < a.Values.Count; i++)
        {
            dot += a.Values[i] * b.Values[i];
        }

        return dot;
    }
}
