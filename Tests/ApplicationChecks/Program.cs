using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using TravelAssistant;
using TravelAssistant.Models;
using TravelAssistant.Services;
using TravelAssistant.Views;

int passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("Nepavyko: " + name);
    Console.WriteLine("OK: " + name);
    passed++;
}
string directory = Path.Combine(Path.GetTempPath(), "TravelAssistantApplication-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(directory);
string filePath = Path.Combine(directory, "users.json");
string? snapshotDirectory = args.FirstOrDefault(argument => argument.StartsWith("--snapshots="))?[12..];
try
{
    await RunUiAsync(async () =>
    {
        var application = new App();
        application.InitializeComponent();
        bool offline = false;
        bool slowWeather = false;
        int countryCalls = 0;
        int weatherCalls = 0;
        int currencyCalls = 0;
        var authentication = new AuthenticationService(new UserStore(filePath));
        using var http = new HttpClient(new FakeHandler(async (message, token) =>
        {
            if (offline) throw new HttpRequestException("Testinis ryšio nebuvimas");
            string path = message.RequestUri!.AbsolutePath;
            if (path.Contains("countries/"))
            {
                countryCalls++;
                return Json("""
                {"data":{"objects":[
                  {"names":{"common":"Lithuania"},"codes":{"alpha_2":"LT"},"region":"Europe","population":2890000,
                   "capitals":[{"name":"Vilnius","coordinates":{"lat":54.68,"lng":25.28}}],"currencies":[{"code":"EUR","name":"Euro"}]},
                  {"names":{"common":"Poland"},"codes":{"alpha_2":"PL"},"region":"Europe","population":37000000,
                   "capitals":[{"name":"Warsaw","coordinates":{"lat":52.23,"lng":21.01}}],"currencies":[{"code":"PLN","name":"Zloty"}]}
                ]}}
                """);
            }
            if (path.Contains("weather"))
            {
                weatherCalls++;
                if (slowWeather) await Task.Delay(150, token);
                return Json("""{"cod":200,"name":"API vietovė","main":{"temp":2.5,"humidity":87},"weather":[{"description":"debesuota"}],"wind":{"speed":3.4},"dt":1797508800}""");
            }
            currencyCalls++;
            if (path == "/v2/currencies") return Json("""
            [{"iso_code":"EUR","name":"Euro","type":"currency"},
             {"iso_code":"USD","name":"US dollar","type":"currency"},
             {"iso_code":"PLN","name":"Zloty","type":"currency"}]
            """);
            string[] pair = path.Split('/');
            string rate = pair[^2] == "USD" ? "0.9" : "1.1";
            return Json($$"""{"date":"2026-12-17","base":"{{pair[^2]}}","quote":"{{pair[^1]}}","rate":{{rate}}} """);
        }));
        var options = new ApiRequestOptions(TimeSpan.FromHours(1), TimeSpan.Zero, TimeSpan.FromSeconds(2));
        RestApiClient Rest(string address) => new(new Uri(address), options, http);
        var window = new MainWindow(authentication,
            new CountryService(Rest("https://api.restcountries.com/"), () => "test-only-key"),
            new WeatherService(Rest("https://api.openweathermap.org/"), () => "test-only-key"),
            new CurrencyService(Rest("https://api.frankfurter.dev/")))
        { Opacity = 0, ShowInTaskbar = false, ShowActivated = false };
        window.Show();
        try
        {
            var tabs = (TabControl)window.FindName("TravelTabs");
            var content = (ContentControl)window.FindName("AuthenticationContent");
            var adminTab = (TabItem)window.FindName("AdministrationTab");
            var countryTab = (TabItem)window.FindName("CountriesTab");
            var weatherTab = (TabItem)window.FindName("WeatherTab");
            var currencyTab = (TabItem)window.FindName("CurrencyTab");
            var countries = (CountriesView)countryTab.Content;
            var weather = (WeatherView)weatherTab.Content;
            var currency = (CurrencyView)currencyTab.Content;
            Check(tabs.Visibility == Visibility.Collapsed && adminTab.Visibility == Visibility.Collapsed, "Prieš prisijungimą kelionių ir administravimo prieiga paslėpta");
            Snapshot(window, "01-login");

            const string password = "Laikina patikros frazė 42!";
            var login = (AuthenticationView)content.Content;
            ((TabControl)login.FindName("AuthenticationTabs")).SelectedIndex = 1;
            await Dispatcher.Yield(DispatcherPriority.Loaded);
            login.UpdateLayout();
            Field<TextBox>(login, "RegisterUsername").Text = "Patikra";
            Field<PasswordBox>(login, "RegisterPassword").Password = password;
            Field<PasswordBox>(login, "ConfirmPassword").Password = password;
            Click(FindButton(login, "Registruotis"));
            await WaitUntilAsync(() => Field<TabControl>(login, "AuthenticationTabs").IsEnabled);
            Check(Field<TextBlock>(login, "StatusText").Text.Contains("sėkminga") && Field<PasswordBox>(login, "RegisterPassword").Password.Length == 0,
                "Registracija per tikrą formą ir PasswordBox išvalymas");
            Field<TextBox>(login, "LoginUsername").Text = "Patikra";
            Field<PasswordBox>(login, "LoginPassword").Password = password;
            Click(FindButton(login, "Prisijungti"));
            await WaitUntilAsync(() => tabs.Visibility == Visibility.Visible);
            Check(authentication.CurrentUser?.Role == UserRole.User && adminTab.Visibility == Visibility.Collapsed &&
                Field<TextBlock>(window, "SessionText").Text.Contains("Patikra"), "Prisijungimas ir User būsena pagrindiniame lange");

            Field<TextBox>(countries, "SearchText").Text = "Lithuania";
            Click(Field<Button>(countries, "SearchButton"));
            await WaitUntilAsync(() => Field<Button>(countries, "SearchButton").IsEnabled);
            var results = Field<ListBox>(countries, "ResultsList");
            results.SelectedIndex = 0;
            Check(Field<TextBlock>(window, "SelectionText").Text.Contains("Lithuania") && Field<ComboBox>(weather, "CapitalPicker").Items.Count == 1,
                "Pasirinkta šalis perduodama bendrai būsenai ir orams");
            Snapshot(window, "02-countries");
            tabs.SelectedItem = weatherTab;
            Click(Field<Button>(weather, "LoadButton"));
            await WaitUntilAsync(() => Field<Button>(weather, "LoadButton").IsEnabled);
            Check(Field<TextBlock>(weather, "DetailsText").Text.Contains("Vilnius"), "Orų gavimas pasirinktos šalies sostinei");
            Click(Field<Button>(weather, "LoadButton"));
            await WaitUntilAsync(() => Field<Button>(weather, "LoadButton").IsEnabled);
            Check(weatherCalls == 1, "Pakartotinis orų gavimas naudoja talpyklą");
            Snapshot(window, "03-weather");

            tabs.SelectedItem = currencyTab;
            await WaitUntilAsync(() => Field<Button>(currency, "ConvertButton").IsEnabled);
            var from = Field<ComboBox>(currency, "FromPicker");
            var to = Field<ComboBox>(currency, "ToPicker");
            Check(to.SelectedItem is Currency { Code: "EUR" }, "Šalies valiuta perduodama konvertavimui");
            to.SelectedItem = to.Items.Cast<Currency>().Single(item => item.Code == "USD");
            Field<TextBox>(currency, "AmountText").Text = "100";
            Click(Field<Button>(currency, "ConvertButton"));
            await WaitUntilAsync(() => Field<Button>(currency, "ConvertButton").IsEnabled);
            Check(Field<TextBlock>(currency, "ResultText").Text.Contains("110,00 USD"), "Konvertavimas bendrame lange");
            int callsBeforeSwap = currencyCalls;
            Click(Field<Button>(currency, "SwapButton"));
            Check(from.SelectedItem is Currency { Code: "USD" } && to.SelectedItem is Currency { Code: "EUR" } &&
                Field<TextBox>(currency, "AmountText").Text == "100" && Field<TextBlock>(currency, "ResultText").Text == "" && currencyCalls == callsBeforeSwap,
                "Apkeitimas sukeičia valiutas, išlaiko sumą ir pats nesiunčia užklausos");
            Click(Field<Button>(currency, "ConvertButton"));
            await WaitUntilAsync(() => Field<Button>(currency, "ConvertButton").IsEnabled);
            Check(Field<TextBlock>(currency, "ResultText").Text.Contains("90,00 EUR"), "Po apkeitimo naudojama atvirkštinė kurso pora");
            Snapshot(window, "04-currency");

            offline = true;
            tabs.SelectedItem = weatherTab;
            Click(Field<Button>(weather, "LoadButton"));
            await WaitUntilAsync(() => Field<Button>(weather, "LoadButton").IsEnabled);
            Check(Field<TextBlock>(weather, "DetailsText").Text.Contains("Vilnius"), "Be interneto galiojanti orų talpykla vis dar veikia");
            tabs.SelectedItem = countryTab;
            results.SelectedIndex = 1;
            tabs.SelectedItem = weatherTab;
            Click(Field<Button>(weather, "LoadButton"));
            await WaitUntilAsync(() => Field<Button>(weather, "LoadButton").IsEnabled);
            Check(Field<TextBlock>(weather, "StatusText").Text.Contains("interneto") && Field<TextBlock>(weather, "DetailsText").Text == "",
                "Be interneto naujai šaliai rodoma klaida, seni orai nerodomi");
            tabs.SelectedItem = currencyTab;
            Click(Field<Button>(currency, "ConvertButton"));
            await WaitUntilAsync(() => Field<Button>(currency, "ConvertButton").IsEnabled);
            Check(Field<TextBlock>(currency, "StatusText").Text.Contains("interneto"), "Be interneto neprieinamas naujos poros kursas paaiškinamas");
            tabs.SelectedItem = countryTab;
            Field<TextBox>(countries, "SearchText").Text = "New country";
            Click(Field<Button>(countries, "SearchButton"));
            await WaitUntilAsync(() => Field<Button>(countries, "SearchButton").IsEnabled);
            Check(results.Items.Count == 0 && Field<TextBlock>(countries, "StatusText").Text.Contains("interneto") &&
                !Field<Button>(weather, "LoadButton").IsEnabled, "Nesėkminga nauja paieška išvalo ir susietą orų pasirinkimą");

            offline = false;
            Field<TextBox>(countries, "SearchText").Text = "Lithuania";
            Click(Field<Button>(countries, "SearchButton"));
            await WaitUntilAsync(() => Field<Button>(countries, "SearchButton").IsEnabled);
            Check(countryCalls == 1, "Pakartotinė šalies paieška panaudoja talpyklą");
            results.SelectedIndex = 1;
            tabs.SelectedItem = weatherTab;
            slowWeather = true;
            Click(Field<Button>(weather, "LoadButton"));
            tabs.SelectedItem = countryTab;
            results.SelectedIndex = 0;
            await Task.Delay(200);
            Check(Field<TextBlock>(weather, "DetailsText").Text == "" && Field<ComboBox>(weather, "CapitalPicker").SelectedItem is Capital { Name: "Vilnius" },
                "Šalies pakeitimas atšaukia pasenusį orų atsakymą");

            await authentication.RegisterAsync("Antras", password, password);
            await authentication.SetupAdministratorAsync();
            Check(adminTab.Visibility == Visibility.Visible, "Admin sąranka iškart atveria administravimo skiltį");
            tabs.SelectedItem = adminTab;
            var administration = (AdministrationView)adminTab.Content;
            await WaitUntilAsync(() => Field<DataGrid>(administration, "UsersGrid").Items.Count == 2);
            var grid = Field<DataGrid>(administration, "UsersGrid");
            grid.SelectedItem = grid.Items.Cast<UserSession>().Single(user => user.Username == "Antras");
            Field<ComboBox>(administration, "RolePicker").SelectedItem = UserRole.Admin;
            Click(FindButton(administration, "Keisti pasirinktą rolę"));
            await WaitUntilAsync(() => Field<TextBlock>(administration, "StatusText").Text == "Rolė išsaugota.");
            Check((await authentication.GetUsersAsync()).Count(user => user.Role == UserRole.Admin) == 2, "Rolės keitimas per administravimo sąsają");
            Snapshot(window, "05-administration");
            await authentication.ChangeRoleAsync(authentication.CurrentUser!.Id, UserRole.User);
            Check(adminTab.Visibility == Visibility.Collapsed && tabs.SelectedItem == countryTab, "Atsisakius Admin teisių skiltis paslepiama ir navigacija grįžta prie šalių");
            Click(Field<Button>(window, "LogoutButton"));
            Check(tabs.Visibility == Visibility.Collapsed && countries.SelectedCountry is null &&
                Field<TextBlock>(weather, "DetailsText").Text == "" && Field<TextBox>(currency, "AmountText").Text == "1",
                "Atsijungimas išvalo visas susijusias skiltis");
            window.Width = window.MinWidth;
            window.Height = window.MinHeight;
            window.UpdateLayout();
            Snapshot(window, "06-minimum-size");
        }
        finally { window.Close(); application.Shutdown(); }
    });

    if (args.Contains("--live"))
    {
        var result = await new CountryService().SearchAsync("Lithuania");
        var country = result.Countries.Single(item => item.Name == "Lithuania");
        Check(!result.IsDemo && country.Code == "LT", "Tikras REST Countries rezultatas Lithuania");
        var capital = country.Capitals.First();
        var weather = await new WeatherService().GetWeatherAsync(country, capital);
        Check(weather.CapitalName == capital.Name && weather.ObservedAt != default, "Tikras OpenWeather atsakymas API pateiktai sostinei");
        var currency = new CurrencyService();
        var supported = await currency.GetCurrenciesAsync();
        var source = country.Currencies.First(item => supported.Any(available => available.Code == item.Code));
        var converted = await currency.ConvertAsync(100m, source.Code, "USD");
        Check(converted.ExchangeRate.Date is not null && converted.ConvertedAmount > 0, "Tikras Frankfurter konvertavimas pasirinktos šalies valiutai");
        Console.WriteLine($"Tikras scenarijus: {country.Name} → {capital.Name}; orų API vietovė: {weather.ApiLocation}; 100 {source.Code} = {converted.ConvertedAmount} USD; data: {converted.ExchangeRate.Date:yyyy-MM-dd}");
    }
    Console.WriteLine($"Sėkmingos bendros aplikacijos patikros: {passed}");
}
finally
{
    foreach (string suffix in new[] { "", ".tmp", ".lock" }) File.Delete(filePath + suffix);
    Directory.Delete(directory);
}

void Snapshot(Window window, string name)
{
    if (snapshotDirectory is null) return;
    Directory.CreateDirectory(snapshotDirectory);
    window.UpdateLayout();
    var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
    var backdrop = new DrawingVisual();
    using (var context = backdrop.RenderOpen())
        context.DrawRectangle(window.Background, null, new Rect(0, 0, window.ActualWidth, window.ActualHeight));
    bitmap.Render(backdrop);
    // Piešiame turinį, kad testinio lango Opacity=0 nepaverstų atvaizdo permatomu.
    bitmap.Render((Visual)window.Content);
    var encoder = new PngBitmapEncoder();
    encoder.Frames.Add(BitmapFrame.Create(bitmap));
    using var output = File.Create(Path.Combine(snapshotDirectory, name + ".png"));
    encoder.Save(output);
}
static HttpResponseMessage Json(string text) => new(HttpStatusCode.OK) { Content = new StringContent(text) };
static T Field<T>(FrameworkElement view, string name) where T : class => (T)view.FindName(name);
static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
static Button FindButton(DependencyObject root, string caption)
{
    for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
    {
        var child = VisualTreeHelper.GetChild(root, i);
        if (child is Button button && Equals(button.Content, caption)) return button;
        try { return FindButton(child, caption); } catch (KeyNotFoundException) { }
    }
    throw new KeyNotFoundException("Mygtukas nerastas: " + caption);
}
static async Task WaitUntilAsync(Func<bool> condition)
{
    for (int i = 0; i < 500; i++) { if (condition()) return; await Task.Delay(10); }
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
