using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using TravelAssistant.Models;
using TravelAssistant.Services;

namespace TravelAssistant.Views;

public partial class CurrencyView : UserControl
{
    private readonly CurrencyService service;
    private readonly LatestRequest request = new();
    private IReadOnlyList<Currency>? currencies;
    private Country? country;
    private bool loadingCatalog;
    private bool updatingSelections;

    public CurrencyView(CurrencyService service)
    {
        InitializeComponent();
        this.service = service;
        Loaded += async (_, _) => { if (currencies is null) await LoadCurrenciesAsync(); };
        Unloaded += (_, _) => Cancel();
    }

    public void SetCountry(Country? selected)
    {
        country = selected;
        if (!loadingCatalog) Cancel();
        ResultText.Text = "";
        ApplyCountryCurrency();
    }

    private void ApplyCountryCurrency()
    {
        updatingSelections = true;
        try
        {
            CountryText.Text = country is null ? "Galite konvertuoti valiutas ir nepasirinkę šalies." :
                $"{country.Name}. Šalies valiutos: " + (country.Currencies.Count == 0 ? "duomenų nėra." :
                    string.Join(", ", country.Currencies.Select(item => item.Code)) + ".");
            if (currencies is null) return;
            ToPicker.SelectedItem = country is null
                ? currencies.FirstOrDefault(item => item.Code == "USD") ?? currencies[0]
                : currencies.FirstOrDefault(item => country.Currencies.Any(local => local.Code == item.Code));
            if (country is not null)
            {
                var unsupported = country.Currencies.Where(local => !currencies.Any(item => item.Code == local.Code)).Select(item => item.Code).ToArray();
                if (unsupported.Length > 0) CountryText.Text += " Nepalaikomos: " + string.Join(", ", unsupported) + ". Galite pasirinkti kitą valiutą.";
                if (ToPicker.SelectedItem is null) CountryText.Text += " Pasirinkite tikslinę valiutą iš sąrašo.";
            }
        }
        finally { updatingSelections = false; UpdateButtons(); }
    }

    private async void Reload_Click(object sender, RoutedEventArgs e) => await LoadCurrenciesAsync();

    private async Task LoadCurrenciesAsync()
    {
        if (request.IsBusy) return;
        var current = request.Begin();
        loadingCatalog = true;
        UpdateButtons();
        StatusText.Text = "Gaunamas valiutų sąrašas…";
        ResultText.Text = "";
        try
        {
            var available = await service.GetCurrenciesAsync(current.Token);
            if (!request.IsCurrent(current.Version)) return;
            currencies = available;
            updatingSelections = true;
            FromPicker.ItemsSource = available;
            ToPicker.ItemsSource = available;
            FromPicker.SelectedItem = available.FirstOrDefault(item => item.Code == "EUR") ?? available[0];
            ApplyCountryCurrency();
            StatusText.Text = "Valiutų sąrašas įkeltas. Įveskite sumą ir spauskite Konvertuoti.";
        }
        catch (OperationCanceledException) { }
        catch (ApiException exception) { if (request.IsCurrent(current.Version)) StatusText.Text = exception.DisplayMessage; }
        finally
        {
            if (request.IsCurrent(current.Version)) loadingCatalog = false;
            updatingSelections = false;
            request.Complete(current.Version);
            UpdateButtons();
        }
    }

    private async void Convert_Click(object sender, RoutedEventArgs e)
    {
        if (request.IsBusy || FromPicker.SelectedItem is not Currency from || ToPicker.SelectedItem is not Currency to) return;
        var current = request.Begin();
        UpdateButtons();
        StatusText.Text = "Konvertuojama…";
        ResultText.Text = "";
        try
        {
            var result = await service.ConvertAsync(CurrencyService.ParseAmount(AmountText.Text), from.Code, to.Code, current.Token);
            if (!request.IsCurrent(current.Version)) return;
            var culture = CultureInfo.GetCultureInfo("lt-LT");
            var rate = result.ExchangeRate;
            bool identical = rate.BaseCurrency == rate.QuoteCurrency;
            ResultText.Text = $"{result.Amount.ToString("0.######", culture)} {from.Code} = " +
                $"{result.ConvertedAmount.ToString(identical ? "0.######" : "N2", culture)} {to.Code}\n" +
                $"Kursas: 1 {from.Code} = {rate.Rate.ToString("G", culture)} {to.Code}\n" +
                (rate.Date is { } date ? $"Kurso data: {date:yyyy-MM-dd}" : "Vienodos valiutos – suma nekeičiama, API užklausa nereikalinga.");
            StatusText.Text = "Konvertavimas atliktas.";
        }
        catch (OperationCanceledException) { }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or ApiException)
        {
            if (request.IsCurrent(current.Version)) StatusText.Text = exception is ApiException apiError ? apiError.DisplayMessage : exception.Message;
        }
        finally { request.Complete(current.Version); UpdateButtons(); }
    }

    private void Currency_Changed(object sender, SelectionChangedEventArgs e) => InputChanged();
    private void Swap_Click(object sender, RoutedEventArgs e)
    {
        if (loadingCatalog || FromPicker.SelectedItem is not Currency from || ToPicker.SelectedItem is not Currency to) return;
        // Abu pasirinkimus pakeičiame kaip vieną veiksmą, sumos neliesdami.
        updatingSelections = true;
        try
        {
            FromPicker.SelectedItem = to;
            ToPicker.SelectedItem = from;
        }
        finally { updatingSelections = false; }
        InputChanged();
        StatusText.Text = "Valiutos apkeistos. Spauskite Konvertuoti.";
    }

    private void Amount_Changed(object sender, TextChangedEventArgs e) => InputChanged();
    private void InputChanged()
    {
        if (ResultText is null || updatingSelections || loadingCatalog) return;
        Cancel();
        ResultText.Text = "";
        StatusText.Text = "Pakeitėte įvestį. Spauskite Konvertuoti.";
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Cancel();
    private void Cancel()
    {
        bool wasBusy = request.IsBusy;
        request.Cancel();
        loadingCatalog = false;
        UpdateButtons();
        if (wasBusy) StatusText.Text = "Užklausa atšaukta.";
    }

    private void UpdateButtons()
    {
        ReloadButton.IsEnabled = !request.IsBusy;
        FromPicker.IsEnabled = ToPicker.IsEnabled = currencies is not null && !loadingCatalog;
        ConvertButton.IsEnabled = !request.IsBusy && FromPicker.SelectedItem is Currency && ToPicker.SelectedItem is Currency;
        SwapButton.IsEnabled = currencies is not null && !loadingCatalog && FromPicker.SelectedItem is Currency && ToPicker.SelectedItem is Currency;
        CancelButton.IsEnabled = request.IsBusy;
    }

    public void Reset()
    {
        Cancel();
        country = null;
        AmountText.Text = "1";
        if (currencies is not null)
            FromPicker.SelectedItem = currencies.FirstOrDefault(item => item.Code == "EUR") ?? currencies[0];
        ApplyCountryCurrency();
        ResultText.Text = "";
        StatusText.Text = "";
    }
}
