using KB.Application.Import;
using KB.Domain.Places;
using KB.Infrastructure.Import;
using Xunit;

namespace KB.Tests.Dataset;

public sealed class HanoiDatasetTests
{
    private static string FindDatasetDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "data", "kb", "hanoi");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate data/kb/hanoi directory.");
    }

    [Fact]
    public async Task Dataset_is_valid_for_import_and_meets_coverage_thresholds()
    {
        var source = new FileSystemKbDatasetSource();
        var validator = new KbDatasetValidator();
        var dataset = await source.ReadAsync(FindDatasetDir(), CancellationToken.None);

        var issues = validator.Validate(dataset, ValidationMode.Import);
        Assert.True(issues.Count == 0, string.Join('\n', issues.Select(i => $"{i.Path}: {i.Message}")));

        var placeIds = dataset.Places.ToDictionary(p => p.Slug, _ => Guid.NewGuid(), StringComparer.Ordinal);
        var placeSummaries = dataset.Places.Select(p =>
        {
            Assert.True(PlaceEnumMapping.TryParseCategory(p.Category, out var category));
            return new PlaceSummary(
                p.Slug,
                category,
                p.Area,
                p.OpeningHours is not null,
                p.Price is not null,
                p.Indoor is not null,
                string.Equals(p.Verification?.Status, "verified", StringComparison.Ordinal));
        }).ToArray();

        var narrationSummaries = dataset.Narrations.Select(n => new NarrationSummary(
            n.Slug,
            placeIds[n.PlaceSlug],
            string.Equals(n.Verification?.Status, "verified", StringComparison.Ordinal))).ToArray();

        var checks = CoverageRules.Evaluate(placeSummaries, narrationSummaries);
        var failed = checks.Where(c => !c.Passed).Select(c => $"{c.Name}: {c.Actual} (need {c.Required})").ToArray();
        Assert.True(failed.Length == 0, string.Join('\n', failed));
    }

    [Fact]
    public async Task Dataset_records_are_unverified()
    {
        var source = new FileSystemKbDatasetSource();
        var dataset = await source.ReadAsync(FindDatasetDir(), CancellationToken.None);

        Assert.All(dataset.Places, p => Assert.Equal("unverified", p.Verification?.Status));
        Assert.All(dataset.Narrations, n => Assert.Equal("unverified", n.Verification?.Status));
        Assert.All(dataset.Places, p => Assert.Null(p.Verification?.VerifiedAt));
        Assert.All(dataset.Narrations, n => Assert.Null(n.Verification?.VerifiedAt));
    }
}
