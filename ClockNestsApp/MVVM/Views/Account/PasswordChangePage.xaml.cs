using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models.AccountModels;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.Services.Account;
using ClockNestsApp.Services.Shared;
using MVVM.Views.Account;

namespace ClockNestsApp.MVVM.Views.Account;

public partial class PasswordChangePage : ContentPage
{
    private readonly UserContextService _userContext;
    private readonly AuthService _authService;
    private readonly ClockNestsApp.Services.Account.Security _security;
    private PasswordPolicyType _policy = PasswordPolicyType.Basic;
    private PasswordChangeData? _resetData;
    private bool _isBusy;

    public PasswordChangeData? ResetData
    {
        get => _resetData;
        set
        {
            _resetData = value;
            TitleLabel.Text = value is null ? "Change password" : "Reset password";
            ChangeButton.Text = value is null ? "Update password" : "Reset password";
            UserNameLabel.Text = value?.Username ?? _userContext.loggedInUser?.EmployeeName;
        }
    }

    public PasswordChangePage(UserContextService userContext, AuthService authService, ClockNestsApp.Services.Account.Security security)
    {
        InitializeComponent();
        _userContext = userContext;
        _authService = authService;
        _security = security;
        UserNameLabel.Text = userContext.loggedInUser?.EmployeeName;

        NewPasswordEntry.PropertyChanged += (s, e) => { if (e.PropertyName == "Text") Validate(); };
        ConfirmPasswordEntry.PropertyChanged += (s, e) => { if (e.PropertyName == "Text") Validate(); };

        Validate();
    }

    private int CompanyId => ResetData?.CompanyId ?? _userContext.loggedInUser?.CompanyId ?? 0;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        SetBusy(true);
        try
        {
            _policy = await _authService.GetPasswordPolicyTypeAsync(CompanyId);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            await ToastView.ShowErrorAsync("Couldn't load the password rules.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void Validate()
    {
        var password = NewPasswordEntry.Text ?? "";
        int passed = 0, total = 0;

        void Check(Label label, bool ok, string text)
        {
            total++;
            if (Show(label, ok, text)) passed++;
        }

        CaseRule.IsVisible = NumberRule.IsVisible = _policy != PasswordPolicyType.Basic;
        SymbolRule.IsVisible = _policy == PasswordPolicyType.Advance;

        Check(LengthRule, password.Length >= 8, "At least 8 characters");

        if (CaseRule.IsVisible)
        {
            Check(CaseRule, password.Any(char.IsUpper) && password.Any(char.IsLower), "Upper and lower case letters");
            Check(NumberRule, password.Any(char.IsDigit), "At least one number");
        }

        if (SymbolRule.IsVisible)
            Check(SymbolRule, password.Any(c => !char.IsLetterOrDigit(c)), "At least one symbol");

        Check(MatchRule, password.Length > 0 && password == ConfirmPasswordEntry.Text, "Both passwords match");

        RuleProgress.Progress = (double)passed / total;
        RuleProgress.ProgressColor = Color.FromArgb(passed == total ? "#159568" : "#168FAE");
        ProgressText.Text = $"{passed} of {total}";

        ChangeButton.IsEnabled = passed == total && !_isBusy;
        ChangeButton.Opacity = ChangeButton.IsEnabled ? 1 : 0.5;
    }
    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        Spinner.IsVisible = Spinner.IsRunning = busy;
        Validate();
    }

    private static bool Show(Label label, bool passed, string text)
    {
        label.Text = (passed ? "✓  " : "○  ") + text;
        label.TextColor = Color.FromArgb(passed ? "#159568" : "#78899A");
        return passed;
    }

    private void OnShowChanged(object? sender, CheckedChangedEventArgs e) =>
        NewPasswordEntry.IsPassword = ConfirmPasswordEntry.IsPassword = !e.Value;

    private async void OnChangeClicked(object? sender, EventArgs e)
    {
        SetBusy(true);
        try
        {
            var username = ResetData?.Username ?? await SecureStorage.Default.GetAsync("login_username");

            if (string.IsNullOrWhiteSpace(username))
            {
                await ToastView.ShowErrorAsync("Please sign in again to change your password.");
                return;
            }

            var result = await _authService.PasswordChange(new PasswordChangeModels
            {
                Id = ResetData?.UserId ?? _userContext.loggedInUser?.UserId ?? 0,
                Username = username,
                CompanyId = CompanyId,
                Password = NewPasswordEntry.Text!,
                IsResetPassword = ResetData is not null,
                AuthCode = ResetData?.AuthCode
            });

            if (!result.Success)
            {
                await ToastView.ShowErrorAsync(result.ErrorMessage ?? "Password update failed.");
                return;
            }

            _security.DeleteCredentials();

            var window = Window;
            var services = Handler!.MauiContext!.Services;

            await ToastView.ShowAsync("Password changed.", true);
            await Task.Delay(2000);

            if (ResetData is not null)
                window!.Page = new NavigationPage(services.GetRequiredService<Login>());
            else
                await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            await ToastView.ShowErrorAsync("Couldn't change the password. Please try again.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e) => await Navigation.PopAsync();
}