using System.Globalization;
using System.Net;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using TravelAssistant.Models;

namespace TravelAssistant.Services;

public sealed class CurrencyService
{
    private readonly RestApiClient client;
    private IReadOnlyList<Currency>? currencies;
    private const decimal MaximumAmount = 1_000_000_000_000m;

    public CurrencyService(RestApiClient? client = null)
    {
        this.client = client ?? new RestApiClient(new Uri("https://api.frankfurter.dev/"), ApiRequestOptions.Currency);
    }

    public async Task<IReadOnlyList<Currency>> GetCurrenciesAsync(CancellationToken cancellationToken = default)
    {
        var response = await client.GetJsonAsync<CurrencyDto[]>("v2/currencies", cancellationToken,
            validate: ValidateCurrencies, waitForRateLimit: true);
        var available = response.Where(item => item.Type == "currency" && IsCode(item.IsoCode))
            .Select(item => new Currency(item.IsoCode!, item.Name)).DistinctBy(item => item.Code)
            .OrderBy(item => item.Code).ToArray();
        if (available.Length == 0)
            throw new ApiException(ApiErrorKind.InvalidJson, "Frankfurter nepateikė palaikomų valiutų.");
        currencies = Array.AsReadOnly(available);
        return currencies;
    }

    public static decimal ParseAmount(string input)
    {
        input = input.Trim();
        // Leidžiame kablelį arba tašką, bet ne tūkstančių skirtukus ar eksponentinį formatą.
        if (!Regex.IsMatch(input, @"\A[0-9]{1,13}([.,][0-9]{1,6})?\z") ||
            !decimal.TryParse(input.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal amount) ||
            amount > MaximumAmount)
            throw new ArgumentException("Įveskite sumą nuo 0 iki 1 000 000 000 000, be tūkstančių skirtukų, su iki 6 skaitmenų po kablelio arba taško.");
        return amount;
    }

    public async Task<CurrencyConversion> ConvertAsync(decimal amount, string from, string to, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        from = from.Trim().ToUpperInvariant();
        to = to.Trim().ToUpperInvariant();
        if (amount < 0 || amount > MaximumAmount || !IsCode(from) || !IsCode(to))
            throw new ArgumentException("Netinkama suma arba valiutos kodas.");
        if (currencies is null)
            throw new InvalidOperationException("Pirmiausia įkelkite palaikomų valiutų sąrašą.");
        if (!currencies.Any(item => item.Code == from) || !currencies.Any(item => item.Code == to))
            throw new ArgumentException("Pasirinkta valiuta nepalaikoma. Pasirinkite kitą iš sąrašo.");
        // Tapatybės atvejui kursas ir data iš tiekėjo nereikalingi; suma neapvalinama.
        if (from == to) return new CurrencyConversion(amount, amount, new ExchangeRate(from, to, 1m, null));

        RateDto response;
        try
        {
            response = await client.GetJsonAsync<RateDto>($"v2/rate/{from}/{to}", cancellationToken,
                validate: value => ValidateRate(value, from, to), waitForRateLimit: true);
        }
        catch (ApiException exception) when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity)
        {
            throw new ApiException(ApiErrorKind.Http, "Šios valiutų poros kursas neprieinamas. Pasirinkite kitą valiutą.", exception.StatusCode);
        }
        try
        {
            decimal converted = decimal.Round(checked(amount * response.Rate!.Value), 2, MidpointRounding.AwayFromZero);
            return new CurrencyConversion(amount, converted, new ExchangeRate(from, to, response.Rate.Value, response.Date));
        }
        catch (OverflowException)
        {
            throw new ArgumentException("Konvertavimo rezultatas per didelis. Sumažinkite sumą.");
        }
    }

    private static bool IsCode(string? code) => Regex.IsMatch(code ?? "", "^[A-Z]{3}$");

    private static void ValidateCurrencies(CurrencyDto[] items)
    {
        if (!items.Any(item => item is not null && item.Type == "currency" && IsCode(item.IsoCode)) ||
            items.Any(item => item is null || string.IsNullOrWhiteSpace(item.IsoCode) ||
            string.IsNullOrWhiteSpace(item.Name) || string.IsNullOrWhiteSpace(item.Type)))
            throw new ApiException(ApiErrorKind.InvalidJson, "Frankfurter pateikė netinkamą valiutų sąrašą.");
    }

    private static void ValidateRate(RateDto rate, string from, string to)
    {
        if (rate.Base != from || rate.Quote != to || rate.Rate is null or <= 0 || rate.Date is null)
            throw new ApiException(ApiErrorKind.InvalidJson, "Frankfurter pateikė nepilną arba kitai valiutų porai skirtą kursą.");
    }

    private sealed record CurrencyDto
    {
        [JsonPropertyName("iso_code")] public string? IsoCode { get; init; }
        public string? Name { get; init; }
        public string? Type { get; init; }
    }
    private sealed record RateDto
    {
        public string? Base { get; init; }
        public string? Quote { get; init; }
        public decimal? Rate { get; init; }
        public DateOnly? Date { get; init; }
    }
}
