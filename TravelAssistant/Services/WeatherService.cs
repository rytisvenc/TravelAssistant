using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using TravelAssistant.Models;

namespace TravelAssistant.Services;

public sealed class WeatherService
{
    private readonly RestApiClient client;
    private readonly Func<string?> getApiKey;

    public WeatherService(RestApiClient? client = null, Func<string?>? getApiKey = null)
    {
        this.client = client ?? new RestApiClient(new Uri("https://api.openweathermap.org/"), ApiRequestOptions.Weather);
        this.getApiKey = getApiKey ?? (() => Environment.GetEnvironmentVariable("OPENWEATHER_API_KEY"));
    }

    public async Task<Weather> GetWeatherAsync(Country country, Capital capital, CancellationToken cancellationToken = default)
    {
        if (!country.Capitals.Contains(capital) || string.IsNullOrWhiteSpace(capital.Name))
            throw new ArgumentException("Pasirinkite galiojančią šalį ir jos sostinę.");
        string? key = getApiKey()?.Trim();
        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException("Nustatykite OPENWEATHER_API_KEY Rider paleidimo konfigūracijoje ir paleiskite programą iš naujo.");
        string encodedKey = Uri.EscapeDataString(key);
        Coordinates? coordinates = capital.Coordinates;
        if (coordinates is null)
        {
            if (!Regex.IsMatch(country.Code ?? "", "^[A-Z]{2}$"))
                throw new InvalidOperationException("Sostinės koordinačių ir šalies kodo nėra. Saugiai nustatyti orų vietos negalima.");
            string query = Uri.EscapeDataString(capital.Name + "," + country.Code);
            var locations = await client.GetJsonAsync<GeocodingDto[]>(
                $"geo/1.0/direct?q={query}&limit=5&appid={encodedKey}", cancellationToken,
                validate: ValidateLocations, waitForRateLimit: true);
            var matches = locations.Where(location => string.Equals(location.Country, country.Code, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length == 0)
                throw new InvalidOperationException("Šios sostinės koordinačių nurodytoje šalyje nerasta.");
            // Vienodas miesto vardas gali reikšti kelias vietoves net vienoje šalyje; nespėjame.
            if (matches.Length > 1)
                throw new InvalidOperationException("Sostinės vieta nevienareikšmė. Pasirinkite sostinę su šalių API pateiktomis koordinatėmis.");
            coordinates = new Coordinates(matches[0].Lat!.Value, matches[0].Lon!.Value);
        }
        if (!IsValid(coordinates.Latitude, coordinates.Longitude))
            throw new ArgumentException("Sostinės koordinatės netinkamos.");

        string latitude = coordinates.Latitude.ToString("R", CultureInfo.InvariantCulture);
        string longitude = coordinates.Longitude.ToString("R", CultureInfo.InvariantCulture);
        // OpenWeather dokumentuoja appid užklausos parametrą; URL su raktu niekur nerodomas.
        var response = await client.GetJsonAsync<WeatherDto>(
            $"data/2.5/weather?lat={latitude}&lon={longitude}&units=metric&lang=lt&appid={encodedKey}",
            cancellationToken, validate: ValidateWeather, waitForRateLimit: true);
        return new Weather(capital.Name, response.Name, response.Main!.Temp!.Value,
            response.Weather![0]!.Description!, response.Main.Humidity!.Value,
            response.Wind!.Speed!.Value, DateTimeOffset.FromUnixTimeSeconds(response.Dt!.Value));
    }

    private static bool IsValid(double latitude, double longitude) =>
        double.IsFinite(latitude) && double.IsFinite(longitude) && latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;

    private static void ValidateLocations(GeocodingDto[] locations)
    {
        if (locations.Any(location => location is null || location.Lat is null || location.Lon is null ||
            !IsValid(location.Lat.Value, location.Lon.Value) || string.IsNullOrWhiteSpace(location.Country)))
            throw new ApiException(ApiErrorKind.InvalidJson, "OpenWeather grąžino netinkamus vietos duomenis.");
    }

    private static void ValidateWeather(WeatherDto response)
    {
        if (response.Cod.ToString() != "200" || response.Main?.Temp is not { } temperature || !double.IsFinite(temperature) ||
            response.Main.Humidity is not (>= 0 and <= 100) || response.Wind?.Speed is not { } speed ||
            !double.IsFinite(speed) || speed < 0 || response.Weather is not { Length: > 0 } ||
            string.IsNullOrWhiteSpace(response.Weather[0]?.Description) || response.Dt is not (>= 0 and <= 253402300799))
            throw new ApiException(ApiErrorKind.InvalidJson, "OpenWeather grąžino nepilnus arba netinkamus orų duomenis.");
    }

    private sealed record GeocodingDto
    {
        public double? Lat { get; init; }
        public double? Lon { get; init; }
        public string? Country { get; init; }
    }
    private sealed record WeatherDto
    {
        public JsonElement Cod { get; init; }
        public MainDto? Main { get; init; }
        public WindDto? Wind { get; init; }
        public DescriptionDto?[]? Weather { get; init; }
        public long? Dt { get; init; }
        public string? Name { get; init; }
    }
    private sealed record MainDto
    {
        public double? Temp { get; init; }
        public int? Humidity { get; init; }
    }
    private sealed record WindDto { public double? Speed { get; init; } }
    private sealed record DescriptionDto { public string? Description { get; init; } }
}
