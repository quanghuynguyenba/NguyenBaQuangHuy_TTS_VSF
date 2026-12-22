using System.Text.RegularExpressions;
using Shared.Kernel;

namespace KB.Domain.Places;

public sealed record NarrationData(
    string Slug,
    string PlaceSlug,
    string Title,
    string Content,
    IReadOnlyList<SourceRef> Sources,
    Verification Verification);

public sealed partial class Narration
{
    public const int MinWords = 150;
    public const int MaxWords = 300;
    public const int MaxContentLength = 3000;

    private Narration()
    {
        Slug = string.Empty;
        Title = string.Empty;
        Content = string.Empty;
        Sources = [];
        Verification = new Verification(VerificationStatus.Unverified, null, null);
        ContentHash = string.Empty;
    }

    public Guid Id { get; private set; }
    public string Slug { get; private set; }
    public Guid PlaceId { get; private set; }
    public string Title { get; private set; }
    public string Content { get; private set; }
    public short WordCount { get; private set; }
    public SourceRef[] Sources { get; private set; }
    public Verification Verification { get; private set; }
    public bool IsActive { get; private set; }
    public string ContentHash { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static int CountWords(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return 0;
        }

        var stripped = MarkdownSymbolsRegex().Replace(markdown, " ");
        return stripped.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    public static Result<Narration> Create(NarrationData data, Guid placeId, DateTimeOffset now)
    {
        var wordCount = CountWords(data.Content);
        if (!IsValid(data, wordCount, DateOnly.FromDateTime(now.UtcDateTime)))
        {
            return Result<Narration>.Failure(KbErrors.InvalidDataset);
        }

        var narration = new Narration
        {
            Id = Guid.NewGuid(),
            PlaceId = placeId,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
        narration.Assign(data, placeId, wordCount);
        narration.ContentHash = ComputeHash(data, placeId);
        return Result<Narration>.Success(narration);
    }

    public Result<bool> ApplyUpdate(NarrationData data, Guid placeId, DateTimeOffset now)
    {
        var wordCount = CountWords(data.Content);
        if (!IsValid(data, wordCount, DateOnly.FromDateTime(now.UtcDateTime)))
        {
            return Result<bool>.Failure(KbErrors.InvalidDataset);
        }

        var newHash = ComputeHash(data, placeId);
        if (IsActive && string.Equals(ContentHash, newHash, StringComparison.Ordinal))
        {
            return Result<bool>.Success(false);
        }

        Assign(data, placeId, wordCount);
        ContentHash = newHash;
        IsActive = true;
        UpdatedAt = now;
        return Result<bool>.Success(true);
    }

    public void Deactivate(DateTimeOffset now)
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;
        UpdatedAt = now;
    }

    private void Assign(NarrationData data, Guid placeId, int wordCount)
    {
        Slug = data.Slug;
        PlaceId = placeId;
        Title = data.Title.Trim();
        Content = data.Content.Trim();
        WordCount = (short)wordCount;
        Sources = data.Sources.Select(s => new SourceRef(s.Url.Trim(), s.Title.Trim())).ToArray();
        Verification = data.Verification;
    }

    private static bool IsValid(NarrationData data, int wordCount, DateOnly today)
    {
        if (!Place.IsValidSlug(data.Slug))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(data.Title) || data.Title.Trim().Length is < 5 or > 200)
        {
            return false;
        }

        if (data.Content.Trim().Length > MaxContentLength || wordCount is < MinWords or > MaxWords)
        {
            return false;
        }

        if (data.Sources.Count is < 1 or > 10 || data.Sources.Any(s => !Place.IsValidHttpsUrl(s.Url) || string.IsNullOrWhiteSpace(s.Title) || s.Title.Length > 200))
        {
            return false;
        }

        return Place.IsValidVerification(data.Verification, today);
    }

    private static string ComputeHash(NarrationData data, Guid placeId) =>
        Places.ContentHash.Compute(new
        {
            content = data.Content.Trim(),
            placeId,
            slug = data.Slug,
            sources = data.Sources.Select(s => new { title = s.Title.Trim(), url = s.Url.Trim() }).ToArray(),
            title = data.Title.Trim(),
            verification = new
            {
                status = data.Verification.Status.ToApiValue(),
                verifiedAt = data.Verification.VerifiedAt?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                verifiedBy = data.Verification.VerifiedBy?.Trim(),
            },
        });

    [GeneratedRegex(@"[#*_>`]+")]
    private static partial Regex MarkdownSymbolsRegex();
}
