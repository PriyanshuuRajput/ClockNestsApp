
using ClockNestsApp.MVVM.Models.AccountModels;
using ClockNestsApp.Services.Account;

namespace ClockNestsApp.MVVM.Views.Account;

public partial class ResetPassword : ContentPage
{
    private readonly AuthService _authService;

    private string? _authCode;
    private int _userId;
    private int _companyId;
    private bool _isResetPassword;
    private bool _isTokenInvalid = true;

    public ResetPassword(AuthService authService)
    {
        InitializeComponent();
        _authService = authService;
    }

    public async Task InitializeAsync(PasswordChangeData data)
    {
        _authCode = data.AuthCode;
        _userId = data.UserId;
        _companyId = data.CompanyId;
        _isResetPassword = data.IsResetPassword;

        UsernameEntry.Text = data.Username ?? "";

        HeadingLabel.Text = _isResetPassword
            ? "Reset your password"
            : "Change your password";

        DescriptionLabel.Text = _isResetPassword
            ? "Choose a new password to regain access to your ClockNest account."
            : "Update your password to keep your ClockNest account secure.";

        FormHeading.Text = _isResetPassword
            ? "Reset Password"
            : "Change Password";

        SubmitButton.Text = _isResetPassword
            ? "Reset Password"
            : "Change Password";

        UsernameLabel.IsVisible = !_isResetPassword;
        UsernameEntry.IsVisible = !_isResetPassword;

        try
        {
            if (_isResetPassword)
            {
                _isTokenInvalid = string.IsNullOrWhiteSpace(_authCode)
                    || !await _authService.ValidatePasswordToken(
                        _authCode, _userId);
            }
            else
            {
                _isTokenInvalid = false;
            }

            if (_isTokenInvalid)
                ShowError("The password reset link is invalid or has expired.");
        }
        catch
        {
            _isTokenInvalid = true;
            ShowError("Unable to validate the password reset link. Please try again.");
        }

        SubmitButton.IsEnabled = !_isTokenInvalid;
    }

    private async void SubmitPassword(object sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        string password = PasswordEntry.Text ?? "";
        string confirmPassword = ConfirmPasswordEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(password))
        {
            ShowError("New password is required.");
            return;
        }

        if (string.IsNullOrWhiteSpace(confirmPassword))
        {
            ShowError("Confirm password is required.");
            return;
        }

        if (password != confirmPassword)
        {
            ShowError("Passwords do not match.");
            return;
        }

        if (password.Length < 6)
        {
            ShowError("Password must be at least 6 characters.");
            return;
        }

        try
        {
            SubmitButton.IsEnabled = false;
            SubmitButton.Text = "Processing...";

            var model = new PasswordChangeModels
            {
                Username = UsernameEntry.Text ?? "",
                Password = password,
                ConfirmPassword = confirmPassword,
                Id = _userId,
                CompanyId = _companyId,
                IsResetPassword = _isResetPassword,
                AuthCode = _authCode
            };

            var result = await _authService.PasswordChange(model);

            if (!result.Success)
            {
                ShowError(result.ErrorMessage ?? "Password change failed.");
                return;
            }

            await DisplayAlertAsync(
                "Success",
                "Your password has been updated successfully.",
                "OK");

            await Navigation.PopToRootAsync();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            SubmitButton.Text = _isResetPassword
                ? "Reset Password"
                : "Change Password";

            SubmitButton.IsEnabled = !_isTokenInvalid;
        }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
