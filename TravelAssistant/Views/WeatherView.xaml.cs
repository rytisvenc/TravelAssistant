using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using TravelAssistant.Models;
using TravelAssistant.Services;

namespace TravelAssistant.Views;

public partial class WeatherView : UserControl
{
    private readonly WeatherService service;
    private readonly LatestRequest request = new();
    private Country? country;

    public WeatherView(WeatherService service)
    {
        InitializeComponent();
        this.service = service;
        Unloaded += (_, _) => Cancel();
    }

    public void SetCountry(Country? selected)
    {
        Cancel();
        country = selected;
        DetailsText.Text = "";
        CountryText.Text = selected?.Name ?? "Pirmiausia pasirinkite šalį skiltyje Šalys.";
        CapitalPicker.ItemsSource = selected?.Capitals;
        CapitalPicker.SelectedIndex = selected?.Capitals.Count > 0 ? 0 : -1;
        StatusText.Text = selected is null ? "" : selected.Capitals.Count == 0
            ? "Ši šalis neturi pateiktų sostinės duomenų. Orų parodyti negalima."
            : "Pasirinkite sostinę ir spauskite Rodyti orus.";
        SetBusy();
    }

    private void Capital_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (DetailsText is null) return;
        Cancel();
        DetailsText.Text = "";
        StatusText.Text = CapitalPicker.SelectedItem is Capital ? "Spauskite Rodyti orus." : "";
    }

    private async void Load_Click(object sender, RoutedEventArgs e)
    {
        if (request.IsBusy || country is null || CapitalPicker.SelectedItem is not Capital capital) return;
        var current = request.Begin();
        SetBusy();
        DetailsText.Text = "";
        StatusText.Text = "Gaunami orų duomenys…";
        try
        {
            var weather = await service.GetWeatherAsync(country, capital, current.Token);
            if (!request.IsCurrent(current.Version)) return;
            var culture = CultureInfo.GetCultureInfo("lt-LT");
            DetailsText.Text = $"Sostinė: {weather.CapitalName}\n" +
                $"Temperatūra: {weather.TemperatureCelsius.ToString("0.#", culture)} °C\n" +
                $"Orų aprašymas: {weather.Description}\nDrėgmė: {weather.HumidityPercent} %\n" +
                $"Vėjo greitis: {weather.WindSpeedMetersPerSecond.ToString("0.#", culture)} m/s\n" +
                $"Duomenų laikas (UTC): {weather.ObservedAt.UtcDateTime:yyyy-MM-dd HH:mm}\n" +
                $"API vietovė: {weather.ApiLocation ?? "Nenurodyta"}";
            StatusText.Text = "Orų duomenys gauti. Pakartotinė užklausa gali naudoti iki 10 min. talpyklą.";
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

    private void Cancel_Click(object sender, RoutedEventArgs e) => Cancel();

    private void Cancel()
    {
        bool wasBusy = request.IsBusy;
        request.Cancel();
        SetBusy();
        if (wasBusy) StatusText.Text = "Orų užklausa atšaukta.";
    }

    private void SetBusy()
    {
        LoadButton.IsEnabled = !request.IsBusy && country is not null && CapitalPicker.SelectedItem is Capital;
        CancelButton.IsEnabled = request.IsBusy;
    }
}
