using ClockNestsApp;
using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.MVVM.Views.Account;
using ClockNestsApp.Services.Shared;
using Plugin.Maui.Biometric;
namespace MVVM.Views.Account;

public partial class Login : ContentPage
{
    private readonly LoginViewModels _viewModel;
    private bool autoBiometricLoginAttempted = false;

    public Login(LoginViewModels viewModels)
    {
        InitializeComponent();

        _viewModel = viewModels;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        BiometricLoginButton.IsVisible = false;

        if (autoBiometricLoginAttempted)
            return;

        autoBiometricLoginAttempted = true;
        await AutoBiometricLoginAsync();
    }

    private static UserContextService GetUserContext() => Application.Current!.Handler!.MauiContext!.Services.GetRequiredService<UserContextService>();

    private void OnUsernameCompleted(object? sender, EventArgs e) => PasswordEntry.Focus();

    private void OnPasswordCompleted(object? sender, EventArgs e)
    {
        if (SignInButton.IsEnabled)
            SignIn(SignInButton, EventArgs.Empty);
    }

    private void OnTogglePassword(object? sender, TappedEventArgs e)
    {
        PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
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
                // TODO: "must change password" check goes here once the flag is known
                OpenDashboard(result.MobileAppDetails, result.User, GetUserContext());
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

    private void OpenDashboard(MobileAppLoginDetails details, User? employee, UserContextService userContextService)
    {
        userContextService.SetSession(details, employee);

        #if ANDROID
                Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.SetBackgroundDrawable(
                    new Android.Graphics.Drawables.ColorDrawable(Android.Graphics.Color.ParseColor("#F3F7FB")));
        #endif

        Application.Current!.Windows[0].Page = new AppShell();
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
    private async Task AutoBiometricLoginAsync()
    {
        try
        {
            var biometric = BiometricAuthenticationService.Default;

            var status = await biometric.GetAuthenticationStatusAsync();
            var hasSaved = await _viewModel.HasSavedCredentialsAsync();
            if (status != BiometricHwStatus.Success || !hasSaved)
                return;

            await PerformBiometricLoginAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Auto Biometric Error: {ex}");
        }
    }
    private async void BiometricSignIn(object sender, EventArgs e)
    {
        await PerformBiometricLoginAsync();
    }

    private async Task PerformBiometricLoginAsync()
    {
        if (_viewModel.IsBusy)
            return;

        try
        {
            var biometric = BiometricAuthenticationService.Default;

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
                BiometricLoginButton.IsVisible = true;
                return;
            }

            var login = await _viewModel.LoginAsync(useSavedCredentials: true);

            if (login.Success && login.MobileAppDetails != null)
            {
                OpenDashboard(login.MobileAppDetails, login.User, GetUserContext());
                return;
            }

            BiometricLoginButton.IsVisible = true;

            await ToastView.ShowErrorAsync(string.IsNullOrWhiteSpace(login.ErrorMessage) ? "Sign in failed. Please use your password." : login.ErrorMessage);
        }
        catch (Exception ex)
        {
            BiometricLoginButton.IsVisible = true;
            System.Diagnostics.Debug.WriteLine($"Biometric Login Error: {ex}");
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
    private void OnRememberMeTapped(object? sender, TappedEventArgs e) => RememberCheckBox.IsChecked = !RememberCheckBox.IsChecked;
}