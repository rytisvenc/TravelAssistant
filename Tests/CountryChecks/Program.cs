using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using TravelAssistant.Services;
using TravelAssistant.Views;

int passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("Nepavyko: " + name);
    Console.WriteLine("OK: " + name);
    passed++;
}
async Task Reject<T>(Func<Task> action, string name) where T : Exception
{
    try { await action(); }
    catch (T) { Check(true, name); return; }
    throw new InvalidOperationException("Tikėtasi klaidos: " + name);
}

const string sample = """
{"data":{"objects":[
 {"names":{"common":"Lithuania","official":"Republic of Lithuania"},"codes":{"alpha_2":"LT"},
  "region":"Europe","population":2890000,"capitals":[{"name":"Vilnius","attributes":{"primary":true},"coordinates":{"lat":54.68,"lng":25.28}}],
  "currencies":[{"code":"EUR","name":"Euro"}]},
 {"names":{"common":"Other"},"codes":{"alpha_2":"ZZ"},"capitals":[{"name":"Second"},{"name":"First","attributes":{"primary":true}}],
  "currencies":[{"code":"USD"},{"code":"EUR"},{"code":"USD"},null,{"code":"bad"}]}
],"meta":{"total":2,"more":false}}}
""";
string body = sample;
Uri? sentUri = null;
string? sentToken = null;
int calls = 0;
using var http = new HttpClient(new FakeHandler((request, _) =>
{
    calls++;
    sentUri = request.RequestUri;
    sentToken = request.Headers.Authorization?.ToString();
    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
}));
var options = new ApiRequestOptions(TimeSpan.FromHours(24), TimeSpan.Zero, TimeSpan.FromSeconds(2));
var rest = new RestApiClient(new Uri("https://api.restcountries.com/"), options, http);
var service = new CountryService(rest, () => "test-only-token");
var result = await service.SearchAsync("Lithuania");
var country = result.Countries[0];
Check(result.Countries.Count == 2 && country.Name == "Lithuania" && country.Code == "LT", "Keli rezultatai ir šalies tapatybė");
Check(country.Population == 2890000 && country.Region == "Europe" && country.OfficialName == "Republic of Lithuania", "Šalies informacija");
Check(country.Capitals.Single().Coordinates?.Latitude == 54.68 && country.Capitals.Single().Name == "Vilnius", "Sostinės koordinatės išsaugotos orams");
Check(result.Countries[1].Capitals[0].Name == "First" && result.Countries[1].Capitals[1].Coordinates is null, "Kelios sostinės ir nežinomos koordinatės");
Check(result.Countries[1].Currencies.Count == 2, "Kelios valiutos, dublikatų ir netinkamų kodų filtravimas");
Check(result.Countries[1].Population is null && result.Countries[1].Region is null, "Trūkstami neprivalomi laukai");
Check(sentToken == "Bearer test-only-token" && sentUri?.Query.Contains("test-only-token") == false, "Raktas tik Authorization antraštėje");
Check(sentUri?.AbsolutePath == "/countries/v5/names.common" && sentUri.Query.Contains("limit=100"), "Ieškoma tik rodomame names.common lauke");
await service.SearchAsync(" Lithuania ");
Check(calls == 1, "Vienodos paieškos naudoja bendrą talpyklą");
await service.SearchAsync("Côte & limit=1 #/");
Check(sentUri!.Query.Contains("%26") && sentUri.Query.Contains("%23") && sentUri.Fragment == "", "URL įvestis nesukuria papildomų parametrų");
foreach (string query in new[] { "", "a", "1234", new string('a', 81), "ab\ncd" })
    await Reject<ArgumentException>(() => service.SearchAsync(query), "Neteisinga paieškos įvestis atmetama");
await Reject<InvalidOperationException>(() => new CountryService(rest, () => null).SearchAsync("Lithuania"), "Trūkstamas raktas paaiškinamas");

body = """{"data":{"objects":[],"meta":{"total":0,"more":false}}}""";
Check((await service.SearchAsync("Empty")).Countries.Count == 0, "Nerasti rezultatai yra tuščias sąrašas");
body = """{"data":{"objects":[{"names":{"common":"Unknown"},"codes":{"alpha_2":"ZZ"},"population":-1,"capitals":[{"name":"Nowhere","coordinates":{"lat":100,"lng":0}}]}],"meta":{"total":101,"more":true}}}""";
var partial = await service.SearchAsync("Unknown");
Check(partial.HasMore && partial.Countries[0].Population is null && partial.Countries[0].Capitals[0].Coordinates is null, "Papildomi rezultatai ir netinkami neprivalomi duomenys");
body = """{"data":{"_demo":{"message":"sample"},"objects":[{"names":{"common":"Canada"},"codes":{"alpha_2":"CA"}}]}}""";
var demo = await service.SearchAsync("Demo");
Check(demo.IsDemo, "Demonstracinis atsakymas pažymimas");
Check(demo.Countries[0].Capitals.Count == 0 && demo.Countries[0].Currencies.Count == 0,
    "Šalis be sostinės ir valiutos duomenų nenutraukia paieškos");
// Plačios paieškos neturi žlugti vien dėl vienos teritorijos nepilno ISO kodo.
body = """
{"data":{"objects":[
 {"names":{"common":"Finland"},"codes":{"alpha_2":"FI"}},
 {"names":{"common":"Scotland"},"codes":{"alpha_2":""}},
 {"names":{"common":"Missing code"}},
 {"names":{"common":"Null code"},"codes":{"alpha_2":null}},
 {"names":{"common":"Invalid code"},"codes":{"alpha_2":"GB-SCT"}},
 {"names":{"common":"Iceland"},"codes":{"alpha_2":" is "}}
],"meta":{"total":6,"more":false}}}
""";
var broad = await service.SearchAsync("land");
Check(broad.Countries.Count == 6 && broad.Countries.Single(item => item.Name == "Finland").Code == "FI",
    "land: nepilnas teritorijos kodas neatmeta tinkamų rezultatų");
Check(broad.Countries.Count(item => item.Code is null) == 4 && broad.Countries.Single(item => item.Name == "Iceland").Code == "IS",
    "Nežinomi kodai saugomi kaip null, tinkami normalizuojami");
Check(!broad.HasMore, "Trūkstami kodai nesukuria klaidingo papildomo puslapio požymio");
body = """
{"data":{"objects":[
 {"names":{"common":"Finland"},"codes":{"alpha_2":"FI"}},
 {"names":{"common":"Iceland"},"codes":{"alpha_2":"IS"}},
 {"names":{"common":"Poland"},"codes":{"alpha_2":"PL"}},
 {"names":{"common":"Thailand"},"codes":{"alpha_2":"TH"}}
],"meta":{"total":4,"more":false}}}
""";
var commonNames = await service.SearchAsync("LaNd");
Check(sentUri!.AbsolutePath == "/countries/v5/names.common" && sentUri.Query.Contains("q=LaNd"),
    "land užklausa nukreipiama į vieną pavadinimo lauką, ne į pavadinimų grupę");
Check(commonNames.Countries.Count == 4 && commonNames.Countries.All(item => item.Name.Contains("land", StringComparison.OrdinalIgnoreCase)),
    "names.common paieškos atsakymas pateikia laukiamas land šalis");
foreach (string invalid in new[] { "{}", "{\"success\":false,\"data\":null}", "{\"errors\":[{\"message\":\"secret\"}]}",
             "{\"data\":{\"objects\":[null]}}", "{\"data\":{\"objects\":[{}]}}", "broken" })
{
    body = invalid;
    int before = calls;
    string query = "Invalid " + before;
    await Reject<ApiException>(() => service.SearchAsync(query), "Netinkama schema ar HTTP 200 klaidos apvalkalas");
    body = sample;
    await service.SearchAsync(query);
    Check(calls == before + 2, "Klaidos apvalkalas nepatenka į talpyklą");
}

// WPF scenarijus vykdomas atskiroje STA gijoje, neliečiant tikrų naudotojų failų.
await RunUiAsync(async () =>
{
    string uiBody = sample;
    using var uiHttp = new HttpClient(new FakeHandler(async (message, token) =>
    {
        if (message.RequestUri!.Query.Contains("Slow")) await Task.Delay(150, token);
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(uiBody) };
    }));
    var uiService = new CountryService(new RestApiClient(new Uri("https://api.restcountries.com/"), options, uiHttp), () => "test-only-token");
    var view = new CountriesView(uiService);
    var window = new Window { Content = view, Width = 820, Height = 650, Opacity = 0, ShowInTaskbar = false, ShowActivated = false };
    window.Show();
    try
    {
        var input = (TextBox)view.FindName("SearchText");
        var search = (Button)view.FindName("SearchButton");
        var list = (ListBox)view.FindName("ResultsList");
        var status = (TextBlock)view.FindName("StatusText");
        var details = (TextBlock)view.FindName("DetailsText");
        input.Text = "Lithuania";
        search.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitUntilAsync(() => search.IsEnabled);
        Check(list.Items.Count == 2, "WPF paieška rodo rezultatus");
        list.SelectedIndex = 0;
        Check(view.SelectedCountry?.Code == "LT" && details.Text.Contains("Vilnius") && details.Text.Contains("EUR"), "WPF pasirinkimas rodo šalies informaciją");
        list.SelectedIndex = 1;
        Check(details.Text.Contains("Duomenų nėra") && details.Text.Contains("First") && details.Text.Contains("USD"), "WPF trūkstamų duomenų ir kelių sostinių rodymas");
        uiBody = """{"data":{"objects":[{"names":{"common":"Scotland"},"codes":{"alpha_2":""}}]}}""";
        input.Text = "land";
        search.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitUntilAsync(() => search.IsEnabled);
        list.SelectedIndex = 0;
        Check(details.Text.Contains("Scotland") && details.Text.Contains("Šalies kodas: Duomenų nėra"), "WPF rodo rezultatą be šalies kodo");
        uiBody = sample;
        input.Text = "Slow";
        search.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(!search.IsEnabled, "WPF krovimo būsena riboja kartojimą");
        input.Text = "Changed";
        await Task.Delay(200);
        Check(list.Items.Count == 0 && search.IsEnabled, "WPF pakeista įvestis atšaukia seną rezultatą");
        uiBody = """{"data":{"objects":[]}}""";
        search.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitUntilAsync(() => search.IsEnabled);
        Check(status.Text.Contains("nerasta"), "WPF tuščios paieškos pranešimas");
        view.Reset();
        Check(input.Text == "" && view.SelectedCountry is null, "Atsijungimui skirtas paieškos išvalymas");
    }
    finally { window.Close(); }
});

if (args.Contains("--live"))
{
    var live = await new CountryService().SearchAsync("Lithuania");
    Check(live.Countries.Count > 0, "Tikras HTTPS atsakymas iš REST Countries v5");
    Console.WriteLine($"Tikro API rezultatas: demonstracinis={live.IsDemo}, pirma šalis={live.Countries[0].Name}, sostinė={live.Countries[0].Capitals.FirstOrDefault()?.Name}");
}
Console.WriteLine($"Sėkmingos šalių patikros: {passed}");

static async Task WaitUntilAsync(Func<bool> condition)
{
    for (int i = 0; i < 200; i++)
    {
        if (condition()) return;
        await Task.Delay(10);
    }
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
