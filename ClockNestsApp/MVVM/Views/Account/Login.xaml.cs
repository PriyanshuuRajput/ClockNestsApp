using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using Plugin.Maui.Biometric;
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

            if (result.Success)
            {
                //await DisplayAlertAsync("Success","Login successful!","OK");
                OpenDashboard();
            }
        }
        finally
        {
            SignInButton.IsEnabled = true;
        }
    }
    private void OpenDashboard()
    {
        Application.Current!.Windows[0].Page =
            new NavigationPage(
                new ClockNestsApp.MVVM.Views.Home.Dashboard.Dashboard());
    }
    private async void ContactUs(object sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Contact us","Please contact ClockNests support.","OK");
    }

    private async void ForgotPassword(
        object sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Forgot password","Password reset functionality is not configured yet.","OK");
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
                // Biometric verification succeeded.
                // Restore and validate the saved server session here.
                OpenDashboard();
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
