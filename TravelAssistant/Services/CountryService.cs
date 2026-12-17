using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using TravelAssistant.Models;

namespace TravelAssistant.Services;

public sealed class CountryService
{
    private readonly RestApiClient client;
    private readonly Func<string?> getApiKey;

    public CountryService(RestApiClient? client = null, Func<string?>? getApiKey = null)
    {
        this.client = client ?? new RestApiClient(new Uri("https://api.restcountries.com/"), ApiRequestOptions.Countries);
        this.getApiKey = getApiKey ?? (() => Environment.GetEnvironmentVariable("RESTCOUNTRIES_API_KEY"));
    }

    public async Task<CountrySearchResult> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        query = query.Trim();
        if (query.Length is < 2 or > 80 || !query.Any(char.IsLetter) || query.Any(char.IsControl))
            throw new ArgumentException("Įveskite 2–80 simbolių anglišką šalies pavadinimą, pvz., Lithuania arba Canada.");
        string? key = getApiKey()?.Trim();
        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException("Nustatykite RESTCOUNTRIES_API_KEY aplinkos kintamąjį ir iš naujo paleiskite programą arba Rider.");

        // Ieškome tik sąraše rodomame names.common, o ne vietiniuose ar alternatyviuose pavadinimuose.
        string path = "countries/v5/names.common?q=" + Uri.EscapeDataString(query) +
            "&limit=100&offset=0&response_fields=names,codes,capitals,region,population,currencies";
        var response = await client.GetJsonAsync<CountryResponse>(path, cancellationToken, key, ValidateResponse);
        var data = response.Data!;
        var countries = data.Objects!.Select(item => new Country(
            item!.Names!.Common!, EmptyToNull(item.Names.Official), NormalizeCountryCode(item.Codes?.Alpha2),
            EmptyToNull(item.Region), item.Population is >= 0 ? item.Population : null,
            Array.AsReadOnly((item.Capitals ?? []).Where(capital => !string.IsNullOrWhiteSpace(capital?.Name))
                .Select(capital => new Capital(capital!.Name!, GetCoordinates(capital.Coordinates), capital.Attributes?.Primary == true))
                .OrderByDescending(capital => capital.IsPrimary).ToArray()),
            Array.AsReadOnly((item.Currencies ?? []).Where(currency => currency is not null &&
                    Regex.IsMatch(currency.Code ?? "", "^[A-Z]{3}$"))
                .Select(currency => new Currency(currency!.Code!, EmptyToNull(currency.Name)))
                .DistinctBy(currency => currency.Code).ToArray())))
            .OrderBy(country => country.Name).ToArray();
        return new CountrySearchResult(Array.AsReadOnly(countries),
            data.Meta?.More == true || data.Meta?.Total > countries.Length, data.Demo is not null);
    }

    private static void ValidateResponse(CountryResponse response)
    {
        // Net HTTP 200 gali turėti success:false / errors; tokio atsakymo nekaupiame talpykloje.
        bool hasErrors = response.Errors is { } errors && errors.ValueKind != JsonValueKind.Null &&
            (errors.ValueKind != JsonValueKind.Array || errors.GetArrayLength() > 0);
        if (response.Success == false || hasErrors)
            throw new ApiException(ApiErrorKind.InvalidJson, "REST Countries grąžino API klaidą. Patikrinkite API paskyros būseną.");
        if (response.Data?.Objects is not { } objects)
            throw new ApiException(ApiErrorKind.InvalidJson, "REST Countries atsakyme nėra šalių sąrašo.");
        if (objects.Any(country => country is null || string.IsNullOrWhiteSpace(country.Names?.Common)))
            throw new ApiException(ApiErrorKind.InvalidJson, "REST Countries rezultatuose trūksta šalies pavadinimo.");
    }

    // Ne visos API pateikiamos teritorijos turi tinkamą ISO kodą; dėl jo neatmetame viso sąrašo.
    private static string? NormalizeCountryCode(string? code)
    {
        code = code?.Trim().ToUpperInvariant();
        return Regex.IsMatch(code ?? "", "^[A-Z]{2}$") ? code : null;
    }

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static Coordinates? GetCoordinates(CoordinatesDto? value) =>
        value?.Lat is >= -90 and <= 90 && value.Lng is >= -180 and <= 180
            ? new Coordinates(value.Lat.Value, value.Lng.Value) : null;

    // DTO atkartoja išorinį JSON; domeno modeliai nuo API laukų pavadinimų nepriklauso.
    private sealed record CountryResponse
    {
        public bool? Success { get; init; }
        public JsonElement? Errors { get; init; }
        public CountryData? Data { get; init; }
    }
    private sealed record CountryData
    {
        public CountryDto?[]? Objects { get; init; }
        public CountryMeta? Meta { get; init; }
        [JsonPropertyName("_demo")] public JsonElement? Demo { get; init; }
    }
    private sealed record CountryMeta
    {
        public int? Total { get; init; }
        public bool? More { get; init; }
    }
    private sealed record CountryDto
    {
        public NamesDto? Names { get; init; }
        public CodesDto? Codes { get; init; }
        public string? Region { get; init; }
        public long? Population { get; init; }
        public CapitalDto?[]? Capitals { get; init; }
        public CurrencyDto?[]? Currencies { get; init; }
    }
    private sealed record NamesDto
    {
        public string? Common { get; init; }
        public string? Official { get; init; }
    }
    private sealed record CodesDto { [JsonPropertyName("alpha_2")] public string? Alpha2 { get; init; } }
    private sealed record CapitalDto
    {
        public string? Name { get; init; }
        public CoordinatesDto? Coordinates { get; init; }
        public AttributesDto? Attributes { get; init; }
    }
    private sealed record AttributesDto { public bool? Primary { get; init; } }
    private sealed record CoordinatesDto
    {
        public double? Lat { get; init; }
        public double? Lng { get; init; }
    }
    private sealed record CurrencyDto
    {
        public string? Code { get; init; }
        public string? Name { get; init; }
    }
}
