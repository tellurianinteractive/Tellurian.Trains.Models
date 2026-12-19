namespace Tellurian.Trains.Models.Layouts;

/// <summary>The side trains keep to on double track in each country.</summary>
public static class CountryExtensionsForTrafficSide
{
    private static readonly HashSet<string> LeftHandCountryCodes =
        [with(StringComparer.OrdinalIgnoreCase), "SE", "GB", "FR", "CH", "IT", "BE"];

    extension(Country country)
    {
        /// <summary>The country's traffic side on double track: right-hand unless it is known to be left-hand.</summary>
        public TrafficSide TrafficSide =>
            LeftHandCountryCodes.Contains(country.CountryCode) ? TrafficSide.LeftHand : TrafficSide.RightHand;
    }
}
