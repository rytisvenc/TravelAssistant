using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using TravelAssistant.Models;
using TravelAssistant.Services;
using TravelAssistant.Views;

int passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("Nepavyko: " + name);
    passed++;
    Console.WriteLine("OK: " + name);
}
async Task Reject<T>(Func<Task> action, string name) where T : Exception
{
    try { await action(); }
    catch (T) { Check(true, name); return; }
    throw new InvalidOperationException("Tikėtasi klaidos: " + name);
}
static Country MakeCountry(params Capital[] capitals) => new("Lithuania", null, "LT", null, null, capitals, []);
static HttpResponseMessage Json(string text) => new(HttpStatusCode.OK) { Content = new StringContent(text) };
const string sample = """{"cod":200,"name":"Vilnius","main":{"temp":-2.5,"humidity":87},"weather":[{"description":"debesuota"}],"wind":{"speed":3.4},"dt":1797508800}""";
var capital = new Capital("Vilnius", new Coordinates(54.68, 25.28), true);
var country = MakeCountry(capital);
string body = sample;
int calls = 0;
Uri? sentUri = null;
using var http = new HttpClient(new FakeHandler((request, _) =>
{
    calls++;
    sentUri = request.RequestUri;
    return Task.FromResult(Json(body));
}));
var options = new ApiRequestOptions(TimeSpan.FromMinutes(10), TimeSpan.Zero, TimeSpan.FromSeconds(2));
WeatherService CreateService(Func<string?>? key = null) => new(
    new RestApiClient(new Uri("https://api.openweathermap.org/"), options, http), key ?? (() => "test-only-key"));
var service = CreateService();
var previousCulture = CultureInfo.CurrentCulture;
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("lt-LT");
try
{
    var weather = await service.GetWeatherAsync(country, capital);
    Check(weather.TemperatureCelsius == -2.5 && weather.HumidityPercent == 87 && weather.WindSpeedMetersPerSecond == 3.4,
        "Temperatūra, drėgmė ir vėjas deserializuoti");
    Check(weather.CapitalName == "Vilnius" && weather.Description == "debesuota" && weather.ObservedAt.ToUnixTimeSeconds() == 1797508800,
        "Sostinė, aprašymas ir API duomenų laikas");
    Check(sentUri!.Query.Contains("lat=54.68") && sentUri.Query.Contains("lon=25.28") && sentUri.Query.Contains("units=metric") &&
        sentUri.Query.Contains("lang=lt") && sentUri.Scheme == "https", "Koordinatės nepriklauso nuo lietuviškos kultūros, naudojami metric ir lt");
    await service.GetWeatherAsync(country, capital);
    Check(calls == 1, "Orų užklausa naudoja talpyklą");
}
finally { CultureInfo.CurrentCulture = previousCulture; }
await Reject<InvalidOperationException>(() => CreateService(() => null).GetWeatherAsync(country, capital), "Trūkstamo rakto paaiškinimas");
await Reject<ArgumentException>(() => service.GetWeatherAsync(MakeCountry(), capital), "Sostinės nebuvimas");
await Reject<ArgumentException>(() => service.GetWeatherAsync(country, new Capital("Other", null, false)), "Sostinė turi priklausyti šaliai");
Check((await service.GetWeatherAsync(country with { Code = null }, capital)).CapitalName == "Vilnius",
    "Koordinačių pakanka orams net be šalies kodo");
var missingLocation = capital with { Coordinates = null };
await Reject<InvalidOperationException>(() => service.GetWeatherAsync(MakeCountry(missingLocation) with { Code = null }, missingLocation),
    "Be kodo ir koordinačių geokodavimas nevykdomas");
var invalidCapital = capital with { Coordinates = new Coordinates(double.NaN, 0) };
await Reject<ArgumentException>(() => service.GetWeatherAsync(MakeCountry(invalidCapital), invalidCapital), "Netinkamų koordinačių atmetimas");

foreach (string invalid in new[] { "{}", "null", "broken", "{\"cod\":401}",
    sample.Replace("87", "101"), sample.Replace("3.4", "-1"), sample.Replace("1797508800", "999999999999"),
    sample.Replace("debesuota", "") })
{
    body = invalid;
    var testService = CreateService();
    await Reject<ApiException>(() => testService.GetWeatherAsync(country, capital), "Nepilnų arba netinkamų orų duomenų atmetimas");
    body = sample;
    Check((await testService.GetWeatherAsync(country, capital)).HumidityPercent == 87, "Netinkamas atsakymas nebuvo išsaugotas talpykloje");
}

foreach (HttpStatusCode status in new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.TooManyRequests })
{
    using var errorHttp = new HttpClient(new FakeHandler((_, _) => Task.FromResult(new HttpResponseMessage(status))));
    var errorService = new WeatherService(new RestApiClient(new Uri("https://api.openweathermap.org/"), options, errorHttp), () => "secret-test-value");
    try { await errorService.GetWeatherAsync(country, capital); throw new Exception("Tikėtasi HTTP klaidos"); }
    catch (ApiException exception)
    {
        Check(exception.StatusCode == status && !exception.ToString().Contains("secret-test-value"), $"HTTP {(int)status} klaida neatskleidžia rakto");
    }
}
using (var errorHttp = new HttpClient(new FakeHandler((_, _) => throw new HttpRequestException("secret-test-value"))))
{
    var errorService = new WeatherService(new RestApiClient(new Uri("https://api.openweathermap.org/"), options, errorHttp), () => "test-key");
    await Reject<ApiException>(() => errorService.GetWeatherAsync(country, capital), "Orų ryšio klaida");
}

var noCoordinates = capital with { Name = "Vilnius & district", Coordinates = null };
string geoBody = """[{"lat":0,"lon":0,"country":"US"},{"lat":54.68,"lon":25.28,"country":"LT"}]""";
int geoCalls = 0;
int weatherCalls = 0;
Uri? geoUri = null;
var timing = Stopwatch.StartNew();
TimeSpan geoSentAt = TimeSpan.Zero;
TimeSpan weatherSentAt = TimeSpan.Zero;
using var geoHttp = new HttpClient(new FakeHandler((message, _) =>
{
    if (message.RequestUri!.AbsolutePath.Contains("geo/"))
    {
        geoCalls++;
        geoUri = message.RequestUri;
        geoSentAt = timing.Elapsed;
        return Task.FromResult(Json(geoBody));
    }
    weatherCalls++;
    weatherSentAt = timing.Elapsed;
    Check(message.RequestUri.Query.Contains("lat=54.68"), "Geokodavimas parenka tik pasirinktos šalies vietą");
    return Task.FromResult(Json(sample));
}));
WeatherService GeoService() => new(new RestApiClient(new Uri("https://api.openweathermap.org/"),
    options with { MinimumInterval = TimeSpan.FromMilliseconds(50) }, geoHttp), () => "test-key");
await GeoService().GetWeatherAsync(MakeCountry(noCoordinates), noCoordinates);
Check(geoCalls == 1 && weatherCalls == 1 && weatherSentAt - geoSentAt >= TimeSpan.FromMilliseconds(35),
    "Geokodavimas ir orai gerbia bendrą dažnio intervalą");
Check(geoUri!.Query.Contains("%26") && Uri.UnescapeDataString(geoUri.Query).Contains(",LT"), "Geokodavimo miestas ir šalies kodas saugiai koduojami");
foreach (string data in new[] { "[]", "[{\"lat\":0,\"lon\":0,\"country\":\"US\"}]", "[{\"lat\":1,\"lon\":2,\"country\":\"LT\"},{\"lat\":2,\"lon\":3,\"country\":\"LT\"}]" })
{
    geoBody = data;
    await Reject<InvalidOperationException>(() => GeoService().GetWeatherAsync(MakeCountry(noCoordinates), noCoordinates), "Nerasta arba nevienareikšmė vieta neatspėjama");
}
geoBody = "[{\"lat\":100,\"lon\":0,\"country\":\"LT\"}]";
await Reject<ApiException>(() => GeoService().GetWeatherAsync(MakeCountry(noCoordinates), noCoordinates), "Geokodavimo atsakymo validacija");

int waitingCalls = 0;
using (var waitingHttp = new HttpClient(new FakeHandler((_, _) =>
{
    waitingCalls++;
    return Task.FromResult(Json(sample));
})))
{
    var waitingClient = new RestApiClient(new Uri("https://api.openweathermap.org/"),
        options with { MinimumInterval = TimeSpan.FromSeconds(10), CacheDuration = TimeSpan.Zero }, waitingHttp);
    await waitingClient.GetJsonAsync<System.Text.Json.JsonElement>("first");
    using var cancellation = new CancellationTokenSource(30);
    await Reject<OperationCanceledException>(() => waitingClient.GetJsonAsync<System.Text.Json.JsonElement>(
        "second", cancellation.Token, waitForRateLimit: true), "Dažnio intervalo laukimas atšaukiamas");
    Check(waitingCalls == 1, "Atšauktas laukimas nesiunčia antros HTTP užklausos");
}

await RunUiAsync(async () =>
{
    bool slow = false;
    using var uiHttp = new HttpClient(new FakeHandler(async (_, token) =>
    {
        if (slow) await Task.Delay(150, token);
        return Json(sample);
    }));
    var uiService = new WeatherService(new RestApiClient(new Uri("https://api.openweathermap.org/"), options with { CacheDuration = TimeSpan.Zero }, uiHttp), () => "test-key");
    var view = new WeatherView(uiService);
    var window = new Window { Content = view, Width = 820, Height = 650, Opacity = 0, ShowInTaskbar = false, ShowActivated = false };
    window.Show();
    try
    {
        var picker = (ComboBox)view.FindName("CapitalPicker");
        var load = (Button)view.FindName("LoadButton");
        var details = (TextBlock)view.FindName("DetailsText");
        var status = (TextBlock)view.FindName("StatusText");
        Check(!load.IsEnabled, "WPF be šalies orų gauti negalima");
        view.SetCountry(country);
        Check(load.IsEnabled && picker.Items.Count == 1, "WPF šalis perduoda sostinę orų skilčiai");
        load.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitUntilAsync(() => load.IsEnabled);
        Check(details.Text.Contains("Vilnius") && details.Text.Contains("°C") && details.Text.Contains("87 %") && details.Text.Contains("m/s") && details.Text.Contains("UTC"), "WPF orų rodmenys su vienetais ir laiku");
        var second = new Capital("Second", new Coordinates(55, 24), false);
        view.SetCountry(MakeCountry(capital, second));
        Check(picker.Items.Count == 2, "WPF galima pasirinkti iš kelių sostinių");
        slow = true;
        load.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(!load.IsEnabled, "WPF krovimas riboja kartojimą");
        picker.SelectedIndex = 1;
        await Task.Delay(200);
        Check(details.Text == "" && load.IsEnabled, "WPF pakeitus sostinę senas atsakymas nerodomas");
        load.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        view.SetCountry(null);
        await Task.Delay(200);
        Check(details.Text == "" && !load.IsEnabled, "WPF atsijungimo išvalymas atšaukia užklausą");
        view.SetCountry(MakeCountry());
        Check(!load.IsEnabled && status.Text.Contains("neturi"), "WPF paaiškina sostinės nebuvimą");
    }
    finally { window.Close(); }
});

if (args.Contains("--live"))
{
    var live = await new WeatherService().GetWeatherAsync(country, capital);
    Check(live.CapitalName == "Vilnius", "Tikra OpenWeather HTTPS užklausa Vilniaus koordinatėms");
    Console.WriteLine($"API vietovė: {live.ApiLocation}; duomenų laikas: {live.ObservedAt:O}");
}
Console.WriteLine($"Sėkmingos orų patikros: {passed}");

static async Task WaitUntilAsync(Func<bool> condition)
{
    for (int i = 0; i < 200; i++) { if (condition()) return; await Task.Delay(10); }
    throw new TimeoutException("Sąsajos patikra neužbaigta.");
}
static Task RunUiAsync(Func<Task> action)
{
    var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var thread = new Thread(() =>
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
        dispatcher.InvokeAsync(async () =>
        {
            try { await action(); completion.SetResult(); }
            catch (Exception exception) { completion.SetException(exception); }
            finally { dispatcher.BeginInvokeShutdown(DispatcherPriority.Background); }
        });
        Dispatcher.Run();
    }) { IsBackground = true };
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    return completion.Task;
}
sealed class FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) => send(request, token);
}
