namespace KB.Domain.Maps;

public enum MapProvider
{
    Goong,
    Osm,
    None,
}

public static class MapProviderExtensions
{
    public static string ToApiValue(this MapProvider provider) => provider switch
    {
        MapProvider.Goong => "goong",
        MapProvider.Osm => "osm",
        MapProvider.None => "none",
        _ => "none",
    };
}
