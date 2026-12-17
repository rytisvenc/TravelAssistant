using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TravelAssistant.Models;
using TravelAssistant.Services;

namespace TravelAssistant.Views;

public partial class CountriesView : UserControl
{
    private readonly CountryService service;
    private readonly LatestRequest request = new();
    public Country? SelectedCountry => ResultsList.SelectedItem as Country;
    public event EventHandler? SelectedCountryChanged;

    public CountriesView(CountryService service)
    {
        InitializeComponent();
        this.service = service;
        Unloaded += (_, _) => CancelSearch();
    }

    private async void Search_Click(object sender, RoutedEventArgs e) => await SearchAsync();

    private async void SearchText_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        await SearchAsync();
    }

    private async Task SearchAsync()
    {
        if (request.IsBusy) return;
        var current = request.Begin();
        SetBusy();
        ResultsList.ItemsSource = null;
        DetailsText.Text = "Šalis nepasirinkta.";
        StatusText.Text = "Ieškoma…";
        try
        {
            var result = await service.SearchAsync(SearchText.Text, current.Token);
            // Atšaukimo nepakanka: atsakymas galėjo būti užbaigtas prieš pakeičiant įvestį.
            if (!request.IsCurrent(current.Version)) return;
            ResultsList.ItemsSource = result.Countries;
            StatusText.Text = result.IsDemo
                ? "Gautas demonstracinis API pavyzdys. Jis neatitinka jūsų paieškos. Tikrai paieškai nustatykite asmeninį RESTCOUNTRIES_API_KEY."
                : result.Countries.Count == 0 ? "Pagal šį pavadinimą šalių nerasta. Bandykite kitą pavadinimą."
                : $"Rasta šalių: {result.Countries.Count}. Pasirinkite šalį sąraše.";
            if (result.HasMore) StatusText.Text += " Rodomi pirmi 100 rezultatų; patikslinkite paiešką.";
        }
        catch (OperationCanceledException) { }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or ApiException)
        {
            if (!request.IsCurrent(current.Version)) return;
            StatusText.Text = exception is ApiException apiError ? apiError.DisplayMessage : exception.Message;
        }
        finally
        {
            request.Complete(current.Version);
            SetBusy();
        }
    }

    private void SearchText_Changed(object sender, TextChangedEventArgs e)
    {
        if (StatusText is null) return; // XAML dar gali būti kuriamas.
        CancelSearch();
        ResultsList.ItemsSource = null;
        DetailsText.Text = "Šalis nepasirinkta.";
        StatusText.Text = "Įvedę pavadinimą spauskite Ieškoti arba Enter.";
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => CancelSearch();

    private void CancelSearch()
    {
        bool wasBusy = request.IsBusy;
        request.Cancel();
        SetBusy();
        if (wasBusy) StatusText.Text = "Paieška atšaukta.";
    }

    private void SetBusy()
    {
        SearchButton.IsEnabled = !request.IsBusy;
        CancelButton.IsEnabled = request.IsBusy;
    }

    public void Reset()
    {
        CancelSearch();
        SearchText.Clear();
        ResultsList.ItemsSource = null;
        DetailsText.Text = "Šalis nepasirinkta.";
        StatusText.Text = "Pasirinkite šalį iš paieškos rezultatų.";
    }

    private void Results_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectedCountryChanged?.Invoke(this, EventArgs.Empty);
        if (SelectedCountry is not { } country)
        {
            DetailsText.Text = "Šalis nepasirinkta.";
            return;
        }
        string capitals = country.Capitals.Count == 0 ? "Sostinės duomenų nėra." :
            string.Join("\n", country.Capitals.Select(capital =>
                capital.Name + (capital.IsPrimary ? " (pagrindinė)" : "") +
                (capital.Coordinates is { } point
                    ? $" – {point.Latitude.ToString("0.####", CultureInfo.InvariantCulture)}, {point.Longitude.ToString("0.####", CultureInfo.InvariantCulture)}"
                    : " – koordinačių nėra")));
        string currencies = country.Currencies.Count == 0 ? "Valiutų duomenų nėra." :
            string.Join(", ", country.Currencies.Select(currency => currency.Name is null ? currency.Code : $"{currency.Code} ({currency.Name})"));
        DetailsText.Text = $"{country.Name}\n{country.OfficialName ?? "Oficialaus pavadinimo nėra"}\n\n" +
            $"Šalies kodas: {country.Code ?? "Duomenų nėra"}\nRegionas: {country.Region ?? "Duomenų nėra"}\n" +
            $"Gyventojų skaičius: {country.Population?.ToString("N0", CultureInfo.GetCultureInfo("lt-LT")) ?? "Duomenų nėra"}\n\n" +
            $"Sostinė (-ės):\n{capitals}\n\nValiuta (-os):\n{currencies}";
    }
}
