using System.Globalization;
using KB.Domain.Places;

namespace KB.Application.Import;

public static class CoverageRules
{
    public static IReadOnlyList<CoverageCheck> Evaluate(
        IReadOnlyList<PlaceSummary> places,
        IReadOnlyList<NarrationSummary> narrations)
    {
        var total = places.Count;
        var historicReligious = places.Count(p => p.Category is PlaceCategory.HistoricSite or PlaceCategory.ReligiousSite);
        var museums = places.Count(p => p.Category == PlaceCategory.Museum);
        var natureParks = places.Count(p => p.Category == PlaceCategory.NaturePark);
        var food = places.Count(p => p.Category == PlaceCategory.Food);
        var cafe = places.Count(p => p.Category == PlaceCategory.Cafe);
        var shopping = places.Count(p => p.Category == PlaceCategory.MarketShopping);
        var entNeighborhood = places.Count(p => p.Category is PlaceCategory.Entertainment or PlaceCategory.Neighborhood);
        var distinctAreas = places.Select(p => p.Area).Distinct(StringComparer.Ordinal).Count();
        var distinctNarrationPlaces = narrations.Select(n => n.PlaceId).Distinct().Count();
        var openingHoursRatio = total == 0 ? 0.0 : (double)places.Count(p => p.HasOpeningHours) / total;
        var indoorCount = places.Count(p => p.HasIndoor);

        return
        [
            new("Place active", "≥ 30", total.ToString(CultureInfo.InvariantCulture), total >= 30),
            new("historic_site + religious_site", "≥ 8", historicReligious.ToString(CultureInfo.InvariantCulture), historicReligious >= 8),
            new("museum", "≥ 5", museums.ToString(CultureInfo.InvariantCulture), museums >= 5),
            new("nature_park", "≥ 4", natureParks.ToString(CultureInfo.InvariantCulture), natureParks >= 4),
            new("food", "≥ 6", food.ToString(CultureInfo.InvariantCulture), food >= 6),
            new("cafe", "≥ 3", cafe.ToString(CultureInfo.InvariantCulture), cafe >= 3),
            new("market_shopping", "≥ 2", shopping.ToString(CultureInfo.InvariantCulture), shopping >= 2),
            new("entertainment + neighborhood", "≥ 2", entNeighborhood.ToString(CultureInfo.InvariantCulture), entNeighborhood >= 2),
            new("Số khu vực (area)", "≥ 4", distinctAreas.ToString(CultureInfo.InvariantCulture), distinctAreas >= 4),
            new("Narration active (mỗi place khác nhau)", "≥ 10", distinctNarrationPlaces.ToString(CultureInfo.InvariantCulture), narrations.Count >= 10 && distinctNarrationPlaces >= 10),
            new("Place có openingHours", "≥ 60%", $"{openingHoursRatio * 100:0}%", openingHoursRatio >= 0.60),
            new("Place có indoor", "100%", total == 0 ? "0%" : $"{(double)indoorCount / total * 100:0}%", total > 0 && indoorCount == total),
        ];
    }
}
