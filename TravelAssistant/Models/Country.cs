namespace TravelAssistant.Models;

public sealed record Coordinates(double Latitude, double Longitude);
public sealed record Capital(string Name, Coordinates? Coordinates, bool IsPrimary);
public sealed record Currency(string Code, string? Name)
{
    public string DisplayName => Name is null ? Code : $"{Code} — {Name}";
}

public sealed record Country(string Name, string? OfficialName, string? Code, string? Region,
    long? Population, IReadOnlyList<Capital> Capitals, IReadOnlyList<Currency> Currencies);

public sealed record CountrySearchResult(IReadOnlyList<Country> Countries, bool HasMore, bool IsDemo);
