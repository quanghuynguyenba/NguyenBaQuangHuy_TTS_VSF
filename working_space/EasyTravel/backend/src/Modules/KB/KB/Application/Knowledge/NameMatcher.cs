using System.Globalization;
using System.Text;

namespace KB.Application.Knowledge;

public static class NameMatcher
{
    public const int MinTermLength = 4;

    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var decomposed = input.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        var prevSpace = false;

        foreach (var ch in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(ch);
                prevSpace = false;
            }
            else if (!prevSpace && sb.Length > 0)
            {
                sb.Append(' ');
                prevSpace = true;
            }
        }

        return sb.ToString().Trim();
    }

    public static IReadOnlyList<Guid> FindPlaceIds(
        string query,
        IEnumerable<(Guid PlaceId, string Name, IReadOnlyList<string> Aliases)> places)
    {
        var normalizedQuery = Normalize(query);
        if (normalizedQuery.Length < MinTermLength)
        {
            return [];
        }

        var paddedQuery = $" {normalizedQuery} ";
        var matched = new List<Guid>();

        foreach (var (placeId, name, aliases) in places)
        {
            if (MatchesTerm(paddedQuery, name) || aliases.Any(a => MatchesTerm(paddedQuery, a)))
            {
                matched.Add(placeId);
            }
        }

        return matched;
    }

    private static bool MatchesTerm(string paddedNormalizedQuery, string rawTerm)
    {
        var normalizedTerm = Normalize(rawTerm);
        if (normalizedTerm.Length < MinTermLength)
        {
            return false;
        }

        return paddedNormalizedQuery.Contains($" {normalizedTerm} ", StringComparison.Ordinal);
    }
}
