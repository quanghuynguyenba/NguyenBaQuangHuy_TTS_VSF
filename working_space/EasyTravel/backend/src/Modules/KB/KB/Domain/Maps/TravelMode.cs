namespace KB.Domain.Maps;

public enum TravelMode
{
    Car,
    Bike,
    Taxi,
}

public static class TravelModeExtensions
{
    public static bool TryParse(string? value, out TravelMode mode)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            mode = TravelMode.Car;
            return true;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "car":
                mode = TravelMode.Car;
                return true;
            case "bike":
                mode = TravelMode.Bike;
                return true;
            case "taxi":
                mode = TravelMode.Taxi;
                return true;
            default:
                mode = TravelMode.Car;
                return false;
        }
    }

    public static string ToApiValue(this TravelMode mode) => mode switch
    {
        TravelMode.Car => "car",
        TravelMode.Bike => "bike",
        TravelMode.Taxi => "taxi",
        _ => "car",
    };
}
