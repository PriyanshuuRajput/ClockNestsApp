
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;

namespace ClockNestsApp.MVVM.Views.Account;

public partial class Forgot : ContentPage
{
    private readonly ForgotPasswordViewModel _forgotPassword;

    public Forgot(ForgotPasswordViewModel forgotPasswordViewModel)
    {
        InitializeComponent();
        _forgotPassword = forgotPasswordViewModel;
    }

    private async void BackToLogin(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void SendResetLink(object sender, EventArgs e)
    {
        string email = EmailEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(email))
        {
            await DisplayAlertAsync("Required","Please enter your email address.", "OK");
            return;
        }

        if (!IsValidEmail(email))
        {
            await DisplayAlertAsync("Invalid Email","Please enter a valid email address.", "OK");
            return;
        }

        try
        {
            _forgotPassword.Email = email;

            var result = await _forgotPassword.ForgotPassword(_forgotPassword);

            if (result.IsSuccess)
            {
                await DisplayAlertAsync("Success","Password reset instructions have been sent to your email.", "OK");
            }
            else
            {
                await DisplayAlertAsync("Failed",result.ErrorMessage ?? "Password reset failed.", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", ex.Message, "OK");
        }
    }

    private bool IsValidEmail(string email)
    {
        return System.Text.RegularExpressions.Regex.IsMatch(email,@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    }

    private async void ContactUs(object sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Contact Us","Please contact your administrator.","OK");
    }
}
