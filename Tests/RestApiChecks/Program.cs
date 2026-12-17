using System.Net;
using System.Net.Http.Headers;
using TravelAssistant.Services;

int passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("Nepavyko: " + name);
    Console.WriteLine("OK: " + name);
    passed++;
}
async Task<TException> Reject<TException>(Func<Task> action, string name) where TException : Exception
{
    try { await action(); }
    catch (TException exception) { Check(true, name); return exception; }
    throw new InvalidOperationException("Tikėtasi klaidos: " + name);
}
static HttpResponseMessage Json(string content = "{\"value\":42}") =>
    new(HttpStatusCode.OK) { Content = new StringContent(content) };

var clock = new ManualClock();
var handler = new FakeHandler((_, _) => Task.FromResult(Json()));
using var http = new HttpClient(handler);
var options = new ApiRequestOptions(TimeSpan.FromMinutes(10), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5));
var api = new RestApiClient(new Uri("https://example.test/"), options, http, clock);
Check((await api.GetJsonAsync<Sample>("data?name=one")).Value == 42, "JSON deserializacija");
await api.GetJsonAsync<Sample>("data?name=one");
Check(handler.Calls == 1, "Talpykla nekuria antros užklausos ir nenaudoja limito");
var rate = await Reject<ApiException>(() => api.GetJsonAsync<Sample>("data?name=two"), "Skirtingos užklausos ribojamos");
Check(rate.Kind == ApiErrorKind.RateLimit && handler.Calls == 1, "Klientinis ribojimas nesikreipia į serverį");
clock.Advance(TimeSpan.FromSeconds(1));
await api.GetJsonAsync<Sample>("data?name=two");
Check(handler.Calls == 2, "Skirtingi parametrai turi skirtingus talpyklos raktus");
clock.Advance(TimeSpan.FromMinutes(11));
await api.GetJsonAsync<Sample>("data?name=one");
Check(handler.Calls == 3, "Pasibaigęs TTL sukuria naują užklausą");
var otherApi = new RestApiClient(new Uri("https://other.test/"), options, http, clock);
await otherApi.GetJsonAsync<Sample>("data");
Check(handler.Calls == 4, "Kito API dažnio limitas nepriklausomas");
await Reject<ArgumentException>(() => api.GetJsonAsync<Sample>("http://example.test/data"), "HTTP atmetamas");
await Reject<ArgumentException>(() => api.GetJsonAsync<Sample>("https://evil.test/data"), "Kitas serveris atmetamas");

// Kiekvienas scenarijus naudoja naują API būseną; jokių tikrų tinklo užklausų.
async Task Run(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send,
    Func<RestApiClient, FakeHandler, Task> scenario, ApiRequestOptions? configuration = null)
{
    var fake = new FakeHandler(send);
    using var client = new HttpClient(fake);
    var rest = new RestApiClient(new Uri("https://example.test/"), configuration ?? options with { MinimumInterval = TimeSpan.Zero }, client, clock);
    await scenario(rest, fake);
}

await Run(async (_, token) => { await Task.Delay(20, token); return Json(); }, async (rest, fake) =>
{
    await Task.WhenAll(rest.GetJsonAsync<Sample>("same"), rest.GetJsonAsync<Sample>("same"));
    Check(fake.Calls == 1, "Lygiagrečios vienodos užklausos naudoja vieną atsakymą");
});

foreach (var code in new[] { 400, 401, 403, 404, 429, 500, 503, 302 })
{
    await Run((_, _) => Task.FromResult(new HttpResponseMessage((HttpStatusCode)code)
    { Content = new StringContent("secret-server-content") }), async (rest, _) =>
    {
        var exception = await Reject<ApiException>(() => rest.GetJsonAsync<Sample>("data?appid=secret-key"), $"HTTP {code} apdorojimas");
        Check(exception.StatusCode == (HttpStatusCode)code && !exception.ToString().Contains("secret-key") &&
            !exception.ToString().Contains("secret-server-content"), $"HTTP {code} neatskleidžia rakto ar kūno");
    });
}

foreach (bool useDate in new[] { false, true })
{
    await Run((_, _) =>
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = useDate
            ? new RetryConditionHeaderValue(clock.GetUtcNow().AddSeconds(60))
            : new RetryConditionHeaderValue(TimeSpan.FromSeconds(60));
        return Task.FromResult(response);
    }, async (rest, fake) =>
    {
        await Reject<ApiException>(() => rest.GetJsonAsync<Sample>("data"), "429 grąžina klaidą be automatinio kartojimo");
        var exception = await Reject<ApiException>(() => rest.GetJsonAsync<Sample>("other"), "Retry-After stabdo viso API užklausas");
        Check(fake.Calls == 1 && exception.RetryAt == clock.GetUtcNow().AddSeconds(60),
            useDate ? "Retry-After HTTP datos forma" : "Retry-After sekundžių forma");
        clock.Advance(TimeSpan.FromSeconds(61));
        await Reject<ApiException>(() => rest.GetJsonAsync<Sample>("other"), "Pasibaigus laukimui vėl galima siųsti");
        Check(fake.Calls == 2, "Laukimo pabaiga leidžia naują užklausą");
    });
}

foreach (string body in new[] { "broken", "null", "", "{}" })
    await Run((_, _) => Task.FromResult(Json(body)), async (rest, fake) =>
    {
        var exception = await Reject<ApiException>(() => rest.GetJsonAsync<Sample>("data"), "Netinkamas, tuščias arba nepilnas JSON");
        Check(exception.Kind == ApiErrorKind.InvalidJson, "JSON klaidos tipas");
        await Reject<ApiException>(() => rest.GetJsonAsync<Sample>("data"), "JSON klaida nekaupiama talpykloje");
        Check(fake.Calls == 2, "Po JSON klaidos atliekama nauja užklausa");
    });

await Run((_, _) => throw new HttpRequestException("https://example.test/?appid=secret-key"), async (rest, _) =>
{
    var exception = await Reject<ApiException>(() => rest.GetJsonAsync<Sample>("data"), "Ryšio klaida");
    Check(exception.Kind == ApiErrorKind.Network && !exception.ToString().Contains("secret-key"), "Ryšio klaida neatskleidžia rakto");
});

await Run(async (_, token) => { await Task.Delay(Timeout.Infinite, token); return Json(); }, async (rest, _) =>
{
    var exception = await Reject<ApiException>(() => rest.GetJsonAsync<Sample>("data"), "Užklausos timeout");
    Check(exception.Kind == ApiErrorKind.Timeout, "Timeout atskirtas nuo naudotojo atšaukimo");
}, options with { RequestTimeout = TimeSpan.FromMilliseconds(30) });

await Run(async (_, token) => { await Task.Delay(Timeout.Infinite, token); return Json(); }, async (rest, _) =>
{
    using var cancellation = new CancellationTokenSource(30);
    await Reject<OperationCanceledException>(() => rest.GetJsonAsync<Sample>("data", cancellation.Token), "Naudotojo atšaukimas išsaugotas");
});

await Run((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
{ Content = new StreamContent(new SlowStream()) }), async (rest, _) =>
{
    var exception = await Reject<ApiException>(() => rest.GetJsonAsync<Sample>("data"), "Timeout galioja ir kūno skaitymui");
    Check(exception.Kind == ApiErrorKind.Timeout, "Lėtas kūnas atpažįstamas kaip timeout");
}, options with { RequestTimeout = TimeSpan.FromMilliseconds(30) });

foreach (bool noStore in new[] { false, true })
    await Run((_, _) =>
    {
        var response = Json();
        response.Headers.CacheControl = new CacheControlHeaderValue { NoStore = noStore, NoCache = !noStore };
        return Task.FromResult(response);
    }, async (rest, fake) =>
    {
        await rest.GetJsonAsync<Sample>("data");
        await rest.GetJsonAsync<Sample>("data");
        Check(fake.Calls == 2, noStore ? "Gerbiamas no-store" : "Gerbiamas no-cache");
    });

await Run((_, _) =>
{
    var response = Json();
    response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = TimeSpan.FromSeconds(10) };
    response.Headers.Age = TimeSpan.FromSeconds(9);
    return Task.FromResult(response);
}, async (rest, fake) =>
{
    await rest.GetJsonAsync<Sample>("data");
    clock.Advance(TimeSpan.FromSeconds(2));
    await rest.GetJsonAsync<Sample>("data");
    Check(fake.Calls == 2, "Max-Age ir Age trumpina talpyklos TTL");
});

await Run((_, _) => Task.FromResult(Json()), async (rest, fake) =>
{
    await rest.GetJsonAsync<Sample>("data", bearerToken: "first");
    await rest.GetJsonAsync<Sample>("data", bearerToken: "second");
    Check(fake.Calls == 2, "Skirtinga autorizacija nesidalija talpyklos įrašu");
});

using (var latest = new LatestRequest())
{
    var first = latest.Begin();
    var second = latest.Begin();
    Check(first.Token.IsCancellationRequested && !latest.IsCurrent(first.Version), "Naujas pasirinkimas atšaukia seną užklausą");
    latest.Complete(first.Version);
    Check(latest.IsBusy && latest.IsCurrent(second.Version), "Senas atsakymas nekeičia naujos užklausos būsenos");
    latest.Complete(second.Version);
    Check(!latest.IsBusy, "Aktualios užklausos pabaiga išvalo krovimo būseną");
    var last = latest.Begin();
    latest.Cancel();
    Check(last.Token.IsCancellationRequested && !latest.IsCurrent(last.Version), "Aiškus atšaukimas neleidžia rodyti seno atsakymo");
}
Console.WriteLine($"Sėkmingos REST patikros: {passed}");

sealed record Sample { public required int Value { get; init; } }
sealed class ManualClock : TimeProvider
{
    private DateTimeOffset now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => now;
    public void Advance(TimeSpan duration) => now += duration;
}
sealed class FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
{
    public int Calls { get; private set; }
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Calls++;
        return send(request, token);
    }
}
sealed class SlowStream : MemoryStream
{
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return 0;
    }
}
