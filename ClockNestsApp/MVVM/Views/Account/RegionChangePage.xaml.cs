using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.Services.Account;
using IconFont.Maui.FontAwesome;
using MVVM.Views.Account;

namespace ClockNestsApp.MVVM.Views.Account;

public partial class RegionChangePage : ContentPage
{
    private readonly RegionViewModel _viewModel = new();
    private readonly AuthService _authService;

    public RegionChangePage(AuthService authService)
    {
        InitializeComponent();
        _authService = authService;
        BindingContext = _viewModel;
    }
    private async void OnIndiaClicked(object? sender, EventArgs e) =>
        await ChangeRegionAsync(RegionType.India, "India");
    private async void OnUkClicked(object? sender, EventArgs e) =>
        await ChangeRegionAsync(RegionType.UnitedKingdom, "United Kingdom");

    private async void OnUsClicked(object? sender, EventArgs e) =>
        await ChangeRegionAsync(RegionType.UnitedStatesOfAmerica, "United States of America");

    private async Task ChangeRegionAsync(RegionType region, string name)
    {
        try
        {
            if (region == _viewModel.Region)
            {
                await ToastView.ShowInfoAsync($"{name} is already selected.");
                return;
            }

            bool ok = await ConfirmationView.ShowAsync(new PopupOptions
            {
                Tone = PopupTone.Danger,
                Icon = FontAwesomeSolid.Globe,
                Title = $"Change region to {name}?",
                Message = "You'll be signed out and need to sign in again.",
                PrimaryText = "Change region",
                PrimaryIcon = FontAwesomeSolid.Globe,
                SecondaryText = "Cancel"
            });
            if (!ok) return;

            var window = Window!;
            var login = Handler!.MauiContext!.Services.GetRequiredService<Login>();

            _viewModel.SetRegion(region);
            _authService.Logout(clearSavedCredentials: true);

            window.Page = new NavigationPage(login);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            await ToastView.ShowErrorAsync("Couldn't change the region. Please try again.");
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e) => await Navigation.PopAsync();
}