using KB.Application.Import;
using Xunit;

namespace KB.Tests.Import;

public sealed class KbDatasetValidatorTests
{
    [Fact]
    public void Duplicate_slug_is_reported()
    {
        var place = ValidPlace("van-mieu");
        var dataset = new KbDataset(
            [place, place with { Name = "Văn Miếu khác" }],
            [],
            new Dictionary<string, string>(),
            []);

        var issues = new KbDatasetValidator().Validate(dataset, ValidationMode.Validate);

        Assert.Contains(issues, i => i.Path == "places[1].slug");
    }

    [Fact]
    public void Import_mode_requires_location()
    {
        var dataset = new KbDataset(
            [ValidPlace("van-mieu") with { Location = null, LocationSource = null }],
            [],
            new Dictionary<string, string>(),
            []);
        var validator = new KbDatasetValidator();

        Assert.DoesNotContain(
            validator.Validate(dataset, ValidationMode.Validate),
            i => i.Path == "places[0].location");
        Assert.Contains(
            validator.Validate(dataset, ValidationMode.Import),
            i => i.Path == "places[0].location");
    }

    [Fact]
    public void Non_https_source_is_reported()
    {
        var place = ValidPlace("van-mieu") with
        {
            Sources = [new SourceRefDto("http://example.com", "Nguồn")],
        };
        var dataset = new KbDataset([place], [], new Dictionary<string, string>(), []);

        var issues = new KbDatasetValidator().Validate(dataset, ValidationMode.Validate);

        Assert.Contains(issues, i => i.Path.StartsWith("places[0].sources", StringComparison.Ordinal));
    }

    private static PlaceDto ValidPlace(string slug) => new(
        slug,
        "Văn Miếu – Quốc Tử Giám",
        ["Văn Miếu"],
        "historic_site",
        "Đống Đa",
        "Văn Miếu",
        "58 Quốc Tử Giám, Hà Nội",
        new LocationDto(21.0276, 105.8355),
        "manual",
        null,
        "Giờ chưa có trong nguồn.",
        null,
        60,
        false,
        "Quần thể di tích thờ Khổng Tử và trường đại học đầu tiên của Việt Nam.",
        ["lịch sử"],
        [new SourceRefDto("https://example.com/van-mieu", "Nguồn")],
        new VerificationDto("unverified", null, null));
}
