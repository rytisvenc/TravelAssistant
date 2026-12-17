using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using TravelAssistant.Services;

namespace TravelAssistant.Views;

public partial class AuthenticationView : UserControl
{
    private readonly AuthenticationService authentication;
    public event EventHandler? LoggedIn;

    public AuthenticationView(AuthenticationService authentication)
    {
        InitializeComponent();
        this.authentication = authentication;
    }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        await RunAsync(async () =>
        {
            await authentication.LoginAsync(LoginUsername.Text, LoginPassword.Password);
            LoggedIn?.Invoke(this, EventArgs.Empty);
        });
    }

    private async void Register_Click(object sender, RoutedEventArgs e)
    {
        await RunAsync(async () =>
        {
            await authentication.RegisterAsync(RegisterUsername.Text, RegisterPassword.Password, ConfirmPassword.Password);
            LoginUsername.Text = RegisterUsername.Text.Trim();
            AuthenticationTabs.SelectedIndex = 0;
            StatusText.Text = "Registracija sėkminga. Dabar prisijunkite.";
        });
    }

    private async Task RunAsync(Func<Task> action)
    {
        AuthenticationTabs.IsEnabled = false;
        StatusText.Text = "Palaukite…";
        try
        {
            await action();
        }
        catch (ArgumentException exception)
        {
            StatusText.Text = exception.Message;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            StatusText.Text = "Nepavyko perskaityti arba išsaugoti vietinių paskyrų. Patikrinkite failą ir prieigos teises; jei veikia kita programos kopija, ją uždarykite. Duomenys nebuvo atkurti iš naujo.";
        }
        finally
        {
            // Slaptažodžiai nelieka valdikliuose po operacijos, taip pat ir klaidos atveju.
            LoginPassword.Clear();
            RegisterPassword.Clear();
            ConfirmPassword.Clear();
            AuthenticationTabs.IsEnabled = true;
        }
    }
}
