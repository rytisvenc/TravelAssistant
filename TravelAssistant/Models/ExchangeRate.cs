namespace TravelAssistant.Models;

public sealed record ExchangeRate(string BaseCurrency, string QuoteCurrency, decimal Rate, DateOnly? Date);
public sealed record CurrencyConversion(decimal Amount, decimal ConvertedAmount, ExchangeRate ExchangeRate);
