namespace TravelAssistant.Models;

public sealed record Weather(string CapitalName, string? ApiLocation, double TemperatureCelsius,
    string Description, int HumidityPercent, double WindSpeedMetersPerSecond, DateTimeOffset ObservedAt);
