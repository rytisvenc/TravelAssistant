using System.Net;

namespace TravelAssistant.Services;

public enum ApiErrorKind { Http, RateLimit, Timeout, Network, InvalidJson }

// Nepridedame originalios išimties ar URL: juose gali būti API raktas.
public sealed class ApiException(ApiErrorKind kind, string message,
    HttpStatusCode? statusCode = null, DateTimeOffset? retryAt = null) : Exception(message)
{
    public ApiErrorKind Kind { get; } = kind;
    public HttpStatusCode? StatusCode { get; } = statusCode;
    public DateTimeOffset? RetryAt { get; } = retryAt;
    public string DisplayMessage => RetryAt is { } time
        ? $"{Message} Bandykite po {time.ToLocalTime():yyyy-MM-dd HH:mm:ss}." : Message;
}
