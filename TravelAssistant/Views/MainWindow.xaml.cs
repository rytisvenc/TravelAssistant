using System.Windows;
using System.IO;
using System.Text.Json;
using TravelAssistant.Models;
using TravelAssistant.Services;

namespace TravelAssistant.Views;

public partial class MainWindow : Window
{
    private readonly AuthenticationService authentication;
    private readonly CountriesView countriesView;
    private readonly WeatherView weatherView;
    private readonly CurrencyView currencyView;

    public MainWindow() : this(new AuthenticationService(new UserStore()), new CountryService(), new WeatherService(), new CurrencyService()) { }

    // Galima perduoti atskirą saugyklą ir API klientus bendro scenarijaus patikrai, neliečiant tikrų paskyrų.
    public MainWindow(AuthenticationService authentication, CountryService countries, WeatherService weather, CurrencyService currency)
    {
        this.authentication = authentication;
        InitializeComponent();
        countriesView = new CountriesView(countries);
        weatherView = new WeatherView(weather);
        currencyView = new CurrencyView(currency);
        CountriesTab.Content = countriesView;
        WeatherTab.Content = weatherView;
        CurrencyTab.Content = currencyView;
        countriesView.SelectedCountryChanged += (_, _) =>
        {
            weatherView.SetCountry(countriesView.SelectedCountry);
            currencyView.SetCountry(countriesView.SelectedCountry);
            UpdateSelectionText();
        };
        ShowAuthentication();
        authentication.SessionChanged += (_, _) => RenderSession();
        Activated += async (_, _) => await RefreshAccessAsync();
        Closed += (_, _) => authentication.Logout();
    }

    private void ShowAuthentication()
    {
        countriesView.Reset();
        weatherView.SetCountry(null);
        currencyView.Reset();
        TravelTabs.SelectedIndex = 0;
        SelectionText.Visibility = Visibility.Collapsed;
        SessionText.Text = "Prisijunkite arba susikurkite vietinę paskyrą.";
        var view = new AuthenticationView(authentication);
        AuthenticationContent.Content = view;
        AuthenticationContent.Visibility = Visibility.Visible;
        TravelTabs.Visibility = Visibility.Collapsed;
        LogoutButton.Visibility = Visibility.Collapsed;
        SetupAdministratorButton.Visibility = Visibility.Collapsed;
        AdministrationTab.Visibility = Visibility.Collapsed;
        AdministrationTab.Content = null;
        Title = "TravelAssistant";
    }

    private void RenderSession()
    {
        if (authentication.CurrentUser is not { } user)
        {
            if (AuthenticationContent.Content is null) ShowAuthentication();
            return;
        }
        AuthenticationContent.Content = null;
        AuthenticationContent.Visibility = Visibility.Collapsed;
        TravelTabs.Visibility = Visibility.Visible;
        LogoutButton.Visibility = Visibility.Visible;
        SetupAdministratorButton.Visibility = authentication.CanSetupAdministrator ? Visibility.Visible : Visibility.Collapsed;
        bool isAdmin = user.Role == UserRole.Admin;
        if (!isAdmin && TravelTabs.SelectedItem == AdministrationTab) TravelTabs.SelectedIndex = 0;
        AdministrationTab.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        if (isAdmin)
            AdministrationTab.Content ??= new AdministrationView(authentication);
        else
            AdministrationTab.Content = null;
        Title = $"TravelAssistant – {user.Username} ({user.Role})";
        SessionText.Text = $"Prisijungęs naudotojas: {user.Username} · Rolė: {user.Role}";
        SelectionText.Visibility = Visibility.Visible;
        UpdateSelectionText();
    }

    private void UpdateSelectionText() => SelectionText.Text = countriesView.SelectedCountry is { } country
        ? $"Pasirinkta šalis: {country.Name}. Jos duomenys perduoti orų ir valiutų skiltims."
        : "Šalis nepasirinkta. Pradėkite skiltyje Šalys; valiutas galite konvertuoti ir be šalies.";

    private async Task RefreshAccessAsync()
    {
        if (authentication.CurrentUser is null) return;
        try { await authentication.RefreshSessionAsync(); }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            authentication.Logout();
            MessageBox.Show(this, "Nepavyko patikrinti paskyros teisių. Prisijunkite iš naujo.", "Paskyros patikra");
        }
    }

    private async void SetupAdministrator_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(this,
                "Kai dar nėra administratoriaus, jūsų paskyrai bus suteikta Admin rolė. Tęsti?",
                "Vietinė administratoriaus sąranka", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        SetupAdministratorButton.IsEnabled = false;
        try { await authentication.SetupAdministratorAsync(); }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException or InvalidOperationException)
        {
            MessageBox.Show(this, "Administratoriaus sąranka nepavyko. Administratorius jau gali būti sukurtas arba naudotojų failas nepasiekiamas.", "Sąranka");
        }
        finally { SetupAdministratorButton.IsEnabled = true; }
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        authentication.Logout();
    }
}
