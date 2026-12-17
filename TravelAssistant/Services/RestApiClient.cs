using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TravelAssistant.Services;

public sealed class RestApiClient
{
    // Vienas HttpClient visai programai; peradresavimai išjungti, kad raktas nepatektų kitam adresatui.
    private static readonly HttpClient SharedClient = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    }) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };

    private readonly HttpClient httpClient;
    private readonly Uri baseAddress;
    private readonly ApiRequestOptions options;
    private readonly TimeProvider clock;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Dictionary<string, CacheEntry> cache = [];
    private DateTimeOffset nextAllowedAt = DateTimeOffset.MinValue;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private sealed record CacheEntry(object Value, DateTimeOffset ExpiresAt);

    public RestApiClient(Uri baseAddress, ApiRequestOptions options,
        HttpClient? httpClient = null, TimeProvider? clock = null)
    {
        if (!baseAddress.IsAbsoluteUri || baseAddress.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(baseAddress.UserInfo) || !string.IsNullOrEmpty(baseAddress.Query) ||
            !string.IsNullOrEmpty(baseAddress.Fragment))
            throw new ArgumentException("API bazinis adresas turi būti HTTPS, be prisijungimo duomenų, užklausos ir fragmento.");
        if (options.CacheDuration < TimeSpan.Zero || options.MinimumInterval < TimeSpan.Zero ||
            options.RequestTimeout <= TimeSpan.Zero || options.RequestTimeout > TimeSpan.FromMinutes(5))
            throw new ArgumentException("Netinkami talpyklos, ribojimo arba timeout parametrai.");
        this.baseAddress = baseAddress;
        this.options = options;
        this.httpClient = httpClient ?? SharedClient;
        this.clock = clock ?? TimeProvider.System;
    }

    public async Task<T> GetJsonAsync<T>(string relativeUrl, CancellationToken cancellationToken = default,
        string? bearerToken = null, Action<T>? validate = null, bool waitForRateLimit = false) where T : notnull
    {
        if (!Uri.TryCreate(baseAddress, relativeUrl, out var address) ||
            address.Scheme != Uri.UriSchemeHttps || address.Host != baseAddress.Host ||
            address.Port != baseAddress.Port || !string.IsNullOrEmpty(address.UserInfo) ||
            !string.IsNullOrEmpty(address.Fragment))
            throw new ArgumentException("Užklausa turi likti tame pačiame HTTPS API serveryje.");

        // Raktas apima URL, tipą ir autorizaciją, bet atminties indekse nelaikome paties API rakto.
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            address.AbsoluteUri + "\n" + typeof(T).AssemblyQualifiedName + "\n" + bearerToken)));
        await gate.WaitAsync(cancellationToken);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var now = clock.GetUtcNow();
            foreach (string expiredKey in cache.Where(pair => pair.Value.ExpiresAt <= now).Select(pair => pair.Key).ToList())
                cache.Remove(expiredKey);
            if (cache.TryGetValue(key, out var entry))
            {
                validate?.Invoke((T)entry.Value);
                return (T)entry.Value;
            }
            if (now < nextAllowedAt)
            {
                if (!waitForRateLimit)
                    throw new ApiException(ApiErrorKind.RateLimit, "Užklausos siunčiamos per dažnai. Palaukite ir bandykite dar kartą.", retryAt: nextAllowedAt);
                // Susijusioms geokodavimo ir orų užklausoms laukiame prieš siuntimą, nekartodami HTTP.
                await Task.Delay(nextAllowedAt - now, clock, cancellationToken);
                now = clock.GetUtcNow();
            }

            using var timeout = new CancellationTokenSource(options.RequestTimeout, clock);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, address);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                if (bearerToken is not null)
                {
                    try { request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken); }
                    catch (FormatException) { throw new ArgumentException("Netinkamas API autorizacijos rakto formatas."); }
                }
                nextAllowedAt = AddDelay(now, options.MinimumInterval);
                using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token);
                if (!response.IsSuccessStatusCode)
                {
                    if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
                    {
                        TimeSpan delay = response.Headers.RetryAfter?.Delta ??
                            (response.Headers.RetryAfter?.Date is { } date ? date - clock.GetUtcNow() : TimeSpan.FromSeconds(30));
                        var retryAt = AddDelay(clock.GetUtcNow(), delay < TimeSpan.Zero ? TimeSpan.Zero : delay);
                        if (retryAt > nextAllowedAt) nextAllowedAt = retryAt;
                    }
                    throw CreateHttpError(response.StatusCode);
                }

                // Tas pats timeout ir atšaukimas apima ir kūno skaitymą, ne vien antraštes.
                await using var stream = await response.Content.ReadAsStreamAsync(linked.Token);
                T value = await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, linked.Token)
                    ?? throw new JsonException();
                linked.Token.ThrowIfCancellationRequested();
                // Konkretus servisas patikrina ir API klaidos apvalkalą, grąžintą su HTTP 200.
                validate?.Invoke(value);
                var lifetime = options.CacheDuration;
                var control = response.Headers.CacheControl;
                if (control?.NoStore == true || control?.NoCache == true) lifetime = TimeSpan.Zero;
                if (control?.MaxAge is { } maxAge)
                {
                    var remaining = maxAge - (response.Headers.Age ?? TimeSpan.Zero);
                    if (remaining < lifetime) lifetime = remaining;
                }
                if (lifetime > TimeSpan.Zero)
                {
                    if (cache.Count >= 100) cache.Remove(cache.Keys.First());
                    cache[key] = new CacheEntry(value, AddDelay(clock.GetUtcNow(), lifetime));
                }
                return value;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (OperationCanceledException)
            { throw new ApiException(ApiErrorKind.Timeout, "API neatsakė per nustatytą laiką. Bandykite dar kartą."); }
            catch (HttpRequestException)
            { throw new ApiException(ApiErrorKind.Network, "Nepavyko susisiekti su API. Patikrinkite interneto ryšį."); }
            catch (IOException)
            { throw new ApiException(ApiErrorKind.Network, "Nutrūko API atsakymo skaitymas. Bandykite dar kartą."); }
            catch (JsonException)
            { throw new ApiException(ApiErrorKind.InvalidJson, "API pateikė netinkamus arba tuščius JSON duomenis."); }
        }
        finally { gate.Release(); }
    }

    private ApiException CreateHttpError(HttpStatusCode status)
    {
        string message = status switch
        {
            HttpStatusCode.BadRequest => "API atmetė užklausos parametrus (400).",
            HttpStatusCode.Unauthorized => "API raktas neteisingas arba nepateiktas (401).",
            HttpStatusCode.Forbidden => "API prieiga uždrausta. Patikrinkite paskyros teises (403).",
            HttpStatusCode.NotFound => "Prašomi API duomenys nerasti (404).",
            HttpStatusCode.TooManyRequests => "Viršytas API užklausų limitas (429). Palaukite prieš bandydami dar kartą.",
            >= HttpStatusCode.InternalServerError => "API serverio klaida. Bandykite vėliau.",
            _ => "API grąžino nesėkmingą HTTP atsakymą."
        };
        return new ApiException(status == HttpStatusCode.TooManyRequests ? ApiErrorKind.RateLimit : ApiErrorKind.Http,
            message, status, status is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable ? nextAllowedAt : null);
    }

    private static DateTimeOffset AddDelay(DateTimeOffset now, TimeSpan delay) =>
        delay > DateTimeOffset.MaxValue - now ? DateTimeOffset.MaxValue : now + delay;
}
