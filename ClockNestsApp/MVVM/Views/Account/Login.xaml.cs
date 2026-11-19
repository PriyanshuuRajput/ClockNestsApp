using ClockNestsApp.MVVM.Models;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.MVVM.Views.Account;
using ClockNestsApp.MVVM.Views.Home.Dashboard;
using ClockNestsApp.Services.Dashboard;
using Plugin.Maui.Biometric;
using System.Text.Json;
namespace MVVM.Views.Account;

public partial class Login : ContentPage
{
    private readonly LoginViewModels _viewModel;

    public Login(LoginViewModels viewModels)
    {
        InitializeComponent();

        _viewModel = viewModels;
        BindingContext = _viewModel;
    }

    private async void SignIn(object sender, EventArgs e)
    {
        if (_viewModel.IsBusy)
            return;

        SignInButton.IsEnabled = false;
        try
        {
            var result = await _viewModel.LoginAsync();

            if (result.Success && result.MobileAppDetails != null)
            {
                var json = JsonSerializer.Serialize(result.MobileAppDetails);
                await SecureStorage.Default.SetAsync("mobile_app_details", json);
                var service = Application.Current.Handler!.MauiContext!.Services;
                var dashboardService = service.GetRequiredService<DashboardService>();
                OpenDashboard(result.MobileAppDetails , result.User, dashboardService);
            }
        }
        finally
        {
            SignInButton.IsEnabled = true;
        }
    }
    private void OpenDashboard(MobileAppLoginDetails details, User? employee , DashboardService dashboardService)
    {
        Application.Current!.Windows[0].Page =
            new NavigationPage(
                new Dashboard(details, employee, dashboardService));
    }
    private async void ContactUs(object sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Contact us","Please contact ClockNests support.","OK");
    }

    private async void ForgotPassword(object sender, TappedEventArgs e)
    {
        try
        {
            var forgotPage = Application.Current!.Handler!.MauiContext!.Services.GetRequiredService<Forgot>();

            await Navigation.PushAsync(forgotPage);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Navigation Error", ex.Message, "OK");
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
                await DisplayAlertAsync("Biometrics unavailable","Please set up fingerprint or Face ID, " +"or sign in using your password.","OK");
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

            var result = await biometric.AuthenticateAsync( request, CancellationToken.None);

            if (result.Status == BiometricResponseStatus.Success)
            {
                var detailsJson = await SecureStorage.Default.GetAsync("mobile_app_details");

                if (string.IsNullOrWhiteSpace(detailsJson))
                {
                    await DisplayAlertAsync("Login required","Please sign in using your password first.","OK");
                    return;
                }

                var details = JsonSerializer.Deserialize<MobileAppLoginDetails>(detailsJson);

                if (details == null)
                    return;

                var services = Application.Current!.Handler!.MauiContext!.Services;

                var dashboardService = services.GetRequiredService<DashboardService>();

                OpenDashboard(details, null, dashboardService);
            }
            else
            {
                await DisplayAlertAsync("Sign in failed","Biometric verification was cancelled or unsuccessful. " +"Please use your password to sign in.","OK");
            }
        }
        catch (Exception)
        {
            await DisplayAlertAsync("Error","Biometric sign in is unavailable. Please use your password.","OK");
        }
    }
    private async void GoogleSignIn_Clicked(
        object sender, EventArgs e)
    {
        await DisplayAlertAsync("Google","Authentication not configured yet.","OK");
    }

    private async void MicrosoftSignIn_Clicked(
        object sender, EventArgs e)
    {
        await DisplayAlertAsync("Microsoft","Authentication not configured yet.","OK");
    }
}
