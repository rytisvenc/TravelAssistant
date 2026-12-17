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
const string catalog = """
[{"iso_code":"EUR","name":"Euro","type":"currency"},
 {"iso_code":"USD","name":"US dollar","type":"currency"},
 {"iso_code":"GBP","name":"Pound sterling","type":"currency"},
 {"iso_code":"BTC","name":"Bitcoin","type":"crypto"},
 {"iso_code":"XAU","name":"Gold","type":"metal"}]
""";
const string sample = """{"date":"2026-12-17","base":"EUR","quote":"USD","rate":1.071}""";
static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body) };
int catalogCalls = 0;
int rateCalls = 0;
string rateBody = sample;
using var http = new HttpClient(new FakeHandler((message, _) =>
{
    if (message.RequestUri!.AbsolutePath == "/v2/currencies") { catalogCalls++; return Task.FromResult(Json(catalog)); }
    rateCalls++;
    return Task.FromResult(Json(rateBody));
}));
var options = new ApiRequestOptions(TimeSpan.FromHours(1), TimeSpan.Zero, TimeSpan.FromSeconds(2));
CurrencyService MakeService() => new(new RestApiClient(new Uri("https://api.frankfurter.dev/"), options, http));
var service = MakeService();
await Reject<InvalidOperationException>(() => service.ConvertAsync(10, "EUR", "USD"), "Pirmiausia reikalingas palaikomų valiutų sąrašas");
var available = await service.GetCurrenciesAsync();
Check(available.Count == 3 && available.All(item => item.Code is not ("BTC" or "XAU")), "Tik įprastos palaikomos valiutos");
await service.GetCurrenciesAsync();
Check(catalogCalls == 1, "Valiutų sąrašas naudojamas iš talpyklos");
var same = await service.ConvertAsync(1.234567m, "EUR", "EUR");
Check(same.ConvertedAmount == 1.234567m && same.ExchangeRate.Rate == 1 && same.ExchangeRate.Date is null && rateCalls == 0,
    "Vienodos valiutos išsaugo sumą ir nevykdo kurso užklausos");
var conversion = await service.ConvertAsync(100m, " eur ", "usd");
Check(conversion.ConvertedAmount == 107.10m && conversion.ExchangeRate.Date == new DateOnly(2026, 12, 17), "100 EUR pagal 1.071 kursą ir API kurso data");
await service.ConvertAsync(200m, "EUR", "USD");
Check(rateCalls == 1, "Tas pats kursas tinka skirtingoms sumoms iš talpyklos");
Check((await service.ConvertAsync(0m, "EUR", "USD")).ConvertedAmount == 0m, "Nulinė suma leidžiama");
foreach (string code in new[] { "JPY", "BTC", "../USD", "US", "USD?x=1" })
    await Reject<ArgumentException>(() => service.ConvertAsync(10, "EUR", code), "Nepalaikomas ar netinkamas valiutos kodas atmetamas");
await Reject<ArgumentException>(() => service.ConvertAsync(-1, "EUR", "USD"), "Neigiama suma atmetama");
await Reject<ArgumentException>(() => service.ConvertAsync(1_000_000_000_001m, "EUR", "USD"), "Per didelė suma atmetama");

foreach (string cultureName in new[] { "lt-LT", "en-US" })
{
    var before = CultureInfo.CurrentCulture;
    try
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
        Check(CurrencyService.ParseAmount(" 123,45 ") == 123.45m && CurrencyService.ParseAmount("123.45") == 123.45m,
            $"Kablelis ir taškas nepriklauso nuo {cultureName} kultūros");
    }
    finally { CultureInfo.CurrentCulture = before; }
}
foreach (string value in new[] { "", "-1", "1 000", "1,234.56", "1.234,56", "1e3", "NaN", "1.1234567", "1000000000001" })
    await Reject<ArgumentException>(() => Task.Run(() => CurrencyService.ParseAmount(value)), "Netinkamas sumos tekstas");
Check(CurrencyService.ParseAmount("1000000000000") == 1_000_000_000_000m, "Didžiausia leidžiama suma");

foreach (string body in new[] { "{}", "null", "broken", sample.Replace("1.071", "0"),
             sample.Replace("1.071", "-1"), sample.Replace("USD", "GBP"), sample.Replace("2026-12-17", "bad-date") })
{
    rateBody = body;
    var isolated = MakeService();
    await isolated.GetCurrenciesAsync();
    await Reject<ApiException>(() => isolated.ConvertAsync(10, "EUR", "USD"), "Netinkamas ar kitai porai skirtas kursas atmetamas");
    rateBody = sample;
    Check((await isolated.ConvertAsync(10, "EUR", "USD")).ConvertedAmount == 10.71m, "Netinkamas kursas nepatenka į talpyklą");
}
rateBody = sample.Replace("1.071", "1.005");
var roundingService = MakeService();
await roundingService.GetCurrenciesAsync();
Check((await roundingService.ConvertAsync(1m, "EUR", "USD")).ConvertedAmount == 1.01m, "Apvalinimas iki 2 skaitmenų AwayFromZero");
rateBody = sample.Replace("1.071", decimal.MaxValue.ToString(CultureInfo.InvariantCulture));
var overflowService = MakeService();
await overflowService.GetCurrenciesAsync();
await Reject<ArgumentException>(() => overflowService.ConvertAsync(2m, "EUR", "USD"), "Rezultato perpildymas apdorojamas");

foreach (string invalidCatalog in new[] { "[]", "[null]", "[{}]", "[{\"iso_code\":\"BTC\",\"name\":\"Bitcoin\",\"type\":\"crypto\"}]" })
{
    using var invalidHttp = new HttpClient(new FakeHandler((_, _) => Task.FromResult(Json(invalidCatalog))));
    var invalidService = new CurrencyService(new RestApiClient(new Uri("https://api.frankfurter.dev/"), options, invalidHttp));
    await Reject<ApiException>(() => invalidService.GetCurrenciesAsync(), "Netinkamas arba be valiutų sąrašas atmetamas");
}
foreach (var status in new[] { HttpStatusCode.NotFound, HttpStatusCode.UnprocessableEntity, HttpStatusCode.TooManyRequests })
{
    using var errorHttp = new HttpClient(new FakeHandler((message, _) => Task.FromResult(
        message.RequestUri!.AbsolutePath == "/v2/currencies" ? Json(catalog) : new HttpResponseMessage(status))));
    var errorService = new CurrencyService(new RestApiClient(new Uri("https://api.frankfurter.dev/"), options, errorHttp));
    await errorService.GetCurrenciesAsync();
    await Reject<ApiException>(() => errorService.ConvertAsync(10, "EUR", "USD"), $"HTTP {(int)status} klaida apdorojama");
}

await RunUiAsync(async () =>
{
    bool slow = false;
    using var uiHttp = new HttpClient(new FakeHandler(async (message, token) =>
    {
        if (message.RequestUri!.AbsolutePath == "/v2/currencies") return Json(catalog);
        if (slow) await Task.Delay(150, token);
        string[] pair = message.RequestUri.AbsolutePath.Split('/');
        return Json(sample.Replace("EUR", pair[^2]).Replace("USD", pair[^1]));
    }));
    var view = new CurrencyView(new CurrencyService(new RestApiClient(new Uri("https://api.frankfurter.dev/"),
        options with { CacheDuration = TimeSpan.Zero }, uiHttp)));
    var window = new Window { Content = view, Width = 820, Height = 650, Opacity = 0, ShowInTaskbar = false, ShowActivated = false };
    window.Show();
    try
    {
        var from = (ComboBox)view.FindName("FromPicker");
        var to = (ComboBox)view.FindName("ToPicker");
        var amount = (TextBox)view.FindName("AmountText");
        var convert = (Button)view.FindName("ConvertButton");
        var result = (TextBlock)view.FindName("ResultText");
        var status = (TextBlock)view.FindName("StatusText");
        await WaitUntilAsync(() => convert.IsEnabled);
        Check(from.Items.Count == 3 && ((Currency)from.SelectedItem).Code == "EUR", "WPF įkelia valiutas ir parenka pradinę");
        amount.Text = "100";
        convert.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitUntilAsync(() => convert.IsEnabled);
        Check(result.Text.Contains("107,10") && result.Text.Contains("2026-12-17"), "WPF rezultatas ir tikra kurso data iš atsakymo");
        view.SetCountry(new Country("Test", null, "ZZ", null, null, [], [new Currency("JPY", null)]));
        Check(to.SelectedItem is null && !convert.IsEnabled && ((TextBlock)view.FindName("CountryText")).Text.Contains("Nepalaikomos: JPY"),
            "WPF nepalaikoma šalies valiuta aiškiai pažymima");
        to.SelectedIndex = 1;
        Check(convert.IsEnabled, "WPF leidžia pasirinkti kitą valiutą");
        view.SetCountry(new Country("Test", null, "ZZ", null, null, [], [new Currency("JPY", null), new Currency("EUR", null)]));
        Check(to.SelectedItem is Currency { Code: "EUR" }, "WPF iš kelių šalies valiutų parenka palaikomą");
        amount.Text = "1,234567";
        convert.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitUntilAsync(() => convert.IsEnabled);
        Check(result.Text.Contains("1,234567 EUR = 1,234567 EUR"), "WPF vienodoms valiutoms nepakeičia sumos");
        amount.Text = "bad";
        convert.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitUntilAsync(() => convert.IsEnabled);
        Check(status.Text.Contains("Įveskite sumą"), "WPF netinkamos sumos pranešimas");
        to.SelectedItem = to.Items.Cast<Currency>().Single(item => item.Code == "USD");
        amount.Text = "10";
        slow = true;
        convert.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(!convert.IsEnabled, "WPF krovimas riboja kartojimą");
        amount.Text = "20";
        await Task.Delay(200);
        Check(result.Text == "" && convert.IsEnabled, "WPF pakeista suma atšaukia seną konvertavimą");
        convert.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        view.Reset();
        await Task.Delay(200);
        Check(result.Text == "" && amount.Text == "1", "WPF atsijungimo išvalymas atšaukia darbą");
    }
    finally { window.Close(); }
});

if (args.Contains("--live"))
{
    var live = new CurrencyService();
    var currencies = await live.GetCurrenciesAsync();
    var result = await live.ConvertAsync(100m, "EUR", "USD");
    Check(currencies.Any(item => item.Code == "EUR") && result.ExchangeRate.Date is not null && result.ConvertedAmount > 0,
        "Tikros Frankfurter v2 HTTPS užklausos");
    Console.WriteLine($"100 EUR = {result.ConvertedAmount} USD; kurso data: {result.ExchangeRate.Date:yyyy-MM-dd}; palaikomos valiutos: {currencies.Count}");
}
Console.WriteLine($"Sėkmingos valiutų patikros: {passed}");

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
