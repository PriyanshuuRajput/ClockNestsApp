using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.MVVM.Views.Account;
using ClockNestsApp.MVVM.Views.Home.Dashboard;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.Shared;
using IconFont.Maui.FontAwesome;
using Plugin.Maui.Biometric;
using System.Text.Json;
namespace MVVM.Views.Account;

public partial class Login : ContentPage
{
    private const string DetailsKey = "mobile_app_details";

    private static readonly Color FocusStroke = Color.FromArgb("#1899B5");
    private static readonly Color NormalStroke = Color.FromArgb("#CBD5E1");

    private readonly LoginViewModels _viewModel;

    public Login(LoginViewModels viewModels)
    {
        InitializeComponent();

        _viewModel = viewModels;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await UpdateBiometricVisibilityAsync();
    }

    private async Task UpdateBiometricVisibilityAsync()
    {
        try
        {
            var status = await BiometricAuthenticationService.Default.GetAuthenticationStatusAsync();
            var saved = await SecureStorage.Default.GetAsync(DetailsKey);

            BiometricLoginButton.IsVisible =
                status == BiometricHwStatus.Success && !string.IsNullOrWhiteSpace(saved);
        }
        catch
        {
            BiometricLoginButton.IsVisible = false;
        }
    }


    //private void OnEntryFocused(object? sender, FocusEventArgs e)
    //{
    //    var border = sender == UsernameEntry ? UsernameBorder : PasswordBorder;
    //    border.Stroke = FocusStroke;
    //    border.StrokeThickness = 1.5;
    //}

    //private void OnEntryUnfocused(object? sender, FocusEventArgs e)
    //{
    //    var border = sender == UsernameEntry ? UsernameBorder : PasswordBorder;
    //    border.Stroke = NormalStroke;
    //    border.StrokeThickness = 1;
    //}

    private void OnUsernameCompleted(object? sender, EventArgs e) => PasswordEntry.Focus();

    private void OnPasswordCompleted(object? sender, EventArgs e)
    {
        if (SignInButton.IsEnabled)
            SignIn(SignInButton, EventArgs.Empty);
    }

    private void OnTogglePassword(object? sender, TappedEventArgs e)
    {
        PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
        //EyeLabel.Text = PasswordEntry.IsPassword
        //    ? FontAwesomeSolid.Eye
        //    : FontAwesomeSolid.EyeSlash;
    }


    private async void SignIn(object sender, EventArgs e)
    {
        if (_viewModel.IsBusy)
            return;

        if (string.IsNullOrWhiteSpace(UsernameEntry.Text))
        {
            UsernameEntry.ErrorText = "Enter your username or e-mail";
            _ = UsernameEntry.ShakeAsync();
            UsernameEntry.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(PasswordEntry.Text))
        {
            PasswordEntry.ErrorText = "Enter your password";
            _ = PasswordEntry.ShakeAsync();
            PasswordEntry.Focus();
            return;
        }

        UsernameEntry.Unfocus();
        PasswordEntry.Unfocus();

        SignInButton.IsEnabled = false;
        try
        {
            var result = await _viewModel.LoginAsync();

            if (result.Success && result.MobileAppDetails != null)
            {
                var json = JsonSerializer.Serialize(result.MobileAppDetails);
                await SecureStorage.Default.SetAsync(DetailsKey, json);
                var dashboardService = Application.Current!.Handler!.MauiContext!.Services
                    .GetRequiredService<DashboardService>();
                var userContextService = Application.Current!.Handler!.MauiContext!.Services
                    .GetRequiredService<UserContextService>();
                OpenDashboard(result.MobileAppDetails, result.User, dashboardService, userContextService);
                return;
            }

            await ToastView.ShowErrorAsync(
                string.IsNullOrWhiteSpace(result.ErrorMessage)
                    ? "Login failed. Please check your credentials."
                    : result.ErrorMessage);
        }
        finally
        {
            SignInButton.IsEnabled = true;
        }
    }

    private void OpenDashboard(MobileAppLoginDetails details, User? employee, DashboardService dashboardService, UserContextService userContextService)
    {
        Application.Current!.Windows[0].Page =
            new NavigationPage(
                new Dashboard(details, employee, dashboardService, userContextService));
    }

    private async void ContactUs(object sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Contact us", "Please contact ClockNests support.", "OK");
    }

    private async void ForgotPassword(object sender, TappedEventArgs e)
    {
        try
        {
            var forgotPage = Application.Current!.Handler!.MauiContext!.Services.GetRequiredService<Forgot>();
            await Navigation.PushAsync(forgotPage);
        }
        catch (Exception)
        {
            await ToastView.ShowErrorAsync("Couldn't open the page. Please try again.");
        }
    }

    private async void BiometricSignIn(object sender, EventArgs e)
    {
        try
        {
            var biometric = BiometricAuthenticationService.Default;

            var status = await biometric.GetAuthenticationStatusAsync();
            if (status != BiometricHwStatus.Success)
            {
                await ToastView.ShowWarningAsync("Set up fingerprint or Face ID, or sign in with your password.");
                return;
            }

            var request = new AuthenticationRequest
            {
                Title = "ClockNests Login",
                Subtitle = "Verify your identity",
                NegativeText = "Use password instead",
                Description = "Authenticate to continue",
                AllowPasswordAuth = false,
                AuthStrength = AuthenticatorStrength.Strong
            };

            var result = await biometric.AuthenticateAsync(request, CancellationToken.None);

            if (result.Status != BiometricResponseStatus.Success)
            {
                await ToastView.ShowInfoAsync("Verification cancelled. Use your password to sign in.");
                return;
            }

            var detailsJson = await SecureStorage.Default.GetAsync(DetailsKey);
            if (string.IsNullOrWhiteSpace(detailsJson))
            {
                await ToastView.ShowWarningAsync("Please sign in with your password first.");
                return;
            }

            var details = JsonSerializer.Deserialize<MobileAppLoginDetails>(detailsJson);
            if (details == null)
            {
                await ToastView.ShowWarningAsync("Please sign in with your password first.");
                return;
            }

            var services = Application.Current!.Handler!.MauiContext!.Services;
            var dashboardService = services.GetRequiredService<DashboardService>();
            var userContextService = services.GetRequiredService<UserContextService>();

            OpenDashboard(details, null, dashboardService, userContextService);
        }
        catch (Exception)
        {
            await ToastView.ShowErrorAsync("Biometric sign in is unavailable. Please use your password.");
        }
    }

    private async void GoogleSignIn_Clicked(object sender, EventArgs e)
    {
        await ToastView.ShowInfoAsync("Google sign-in isn't configured yet.");
    }

    private async void MicrosoftSignIn_Clicked(object sender, EventArgs e)
    {
        await ToastView.ShowInfoAsync("Microsoft sign-in isn't configured yet.");
    }
}