using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using TravelAssistant.Models;
using TravelAssistant.Services;

namespace TravelAssistant.Views;

public partial class AdministrationView : UserControl
{
    private readonly AuthenticationService authentication;
    private bool isBusy;

    public AdministrationView(AuthenticationService authentication)
    {
        InitializeComponent();
        this.authentication = authentication;
        RolePicker.ItemsSource = Enum.GetValues<UserRole>();
        RolePicker.SelectedItem = UserRole.User;
        Loaded += async (_, _) => await RunAsync(RefreshUsersAsync);
    }

    private async Task RefreshUsersAsync() => UsersGrid.ItemsSource = await authentication.GetUsersAsync();

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RunAsync(RefreshUsersAsync);

    private async void ChangeRole_Click(object sender, RoutedEventArgs e)
    {
        if (UsersGrid.SelectedItem is not UserSession user || RolePicker.SelectedItem is not UserRole role)
        {
            StatusText.Text = "Pasirinkite naudotoją ir naują rolę.";
            return;
        }
        await RunAsync(async () =>
        {
            await authentication.ChangeRoleAsync(user.Id, role);
            if (authentication.CurrentUser?.Role == UserRole.Admin)
                await RefreshUsersAsync();
            StatusText.Text = "Rolė išsaugota.";
        });
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (isBusy) return;
        isBusy = true;
        ActionsPanel.IsEnabled = false;
        UsersGrid.IsEnabled = false;
        StatusText.Text = "Palaukite…";
        try
        {
            await action();
            if (StatusText.Text == "Palaukite…") StatusText.Text = "Sąrašas atnaujintas.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            StatusText.Text = exception.Message;
            if (exception is UnauthorizedAccessException) UsersGrid.ItemsSource = null;
        }
        catch (Exception exception) when (exception is IOException or JsonException)
        {
            UsersGrid.ItemsSource = null;
            StatusText.Text = "Nepavyko pasiekti naudotojų failo. Patikrinkite failą, teises ir kitas programos kopijas.";
        }
        finally
        {
            ActionsPanel.IsEnabled = true;
            UsersGrid.IsEnabled = true;
            isBusy = false;
        }
    }
}
