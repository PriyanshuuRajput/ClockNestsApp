using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using System.Text.RegularExpressions;

namespace ClockNestsApp.MVVM.Views.Account;

public partial class Forgot : ContentPage
{
    private const int ResendCooldownSeconds = 30;

    private static readonly Color FocusStroke = Color.FromArgb("#1899B5");
    private static readonly Color NormalStroke = Color.FromArgb("#CBD5E1");
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    private readonly ForgotPasswordViewModel _forgotPassword;
    private bool _isSending;
    private CancellationTokenSource? _cooldownCts;

    public Forgot(ForgotPasswordViewModel forgotPasswordViewModel)
    {
        InitializeComponent();
        _forgotPassword = forgotPasswordViewModel;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _cooldownCts?.Cancel();
    }

    // ---------- Field UX ----------

    //private void OnEmailFocused(object? sender, FocusEventArgs e)
    //{
    //    EmailBorder.Stroke = FocusStroke;
    //    EmailBorder.StrokeThickness = 1.5;
    //}

    //private void OnEmailUnfocused(object? sender, FocusEventArgs e)
    //{
    //    EmailBorder.Stroke = NormalStroke;
    //    EmailBorder.StrokeThickness = 1;
    //}

    private void OnEmailCompleted(object? sender, EventArgs e)
    {
        if (SendResetButton.IsEnabled)
            SendResetLink(SendResetButton, EventArgs.Empty);
    }

    // ---------- Actions ----------

    private async void SendResetLink(object? sender, EventArgs e)
    {
        if (_isSending)
            return;

        string email = EmailEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(email))
        {
            EmailEntry.ErrorText = "Enter your e-mail address";
            _ = EmailEntry.ShakeAsync();
            EmailEntry.Focus();
            return;
        }

        if (!EmailRegex.IsMatch(email))
        {
            EmailEntry.ErrorText = "Enter a valid e-mail address";
            _ = EmailEntry.ShakeAsync();
            EmailEntry.Focus();
            return;
        }

        EmailEntry.Unfocus();
        SetSending(true);

        bool started = false;
        try
        {
            _forgotPassword.Email = email;
            var result = await _forgotPassword.ForgotPassword(_forgotPassword);

            if (result.IsSuccess)
            {
                await ToastView.ShowSuccessAsync("Reset instructions sent. Check your inbox.");
                started = true;
            }
            else
            {
                await ToastView.ShowErrorAsync(result.ErrorMessage ?? "Password reset failed.");
            }
        }
        catch (HttpRequestException)
        {
            await ToastView.ShowErrorAsync("Can't reach the server. Check your connection and try again.");
        }
        catch (Exception)
        {
            await ToastView.ShowErrorAsync("Something went wrong. Please try again.");
        }
        finally
        {
            SetSending(false);
        }

        if (started)
            await StartCooldownAsync();
    }

    private void SetSending(bool sending)
    {
        _isSending = sending;
        SendResetButton.IsEnabled = !sending;
        SendResetButton.Opacity = sending ? 0.7 : 1;
        SendResetButton.Text = sending ? "Sending..." : "Send reset link";
    }

    private async Task StartCooldownAsync()
    {
        _cooldownCts?.Cancel();
        var cts = _cooldownCts = new CancellationTokenSource();

        SendResetButton.IsEnabled = false;
        SendResetButton.Opacity = 0.7;

        try
        {
            for (int s = ResendCooldownSeconds; s > 0; s--)
            {
                SendResetButton.Text = $"Resend in {s}s";
                await Task.Delay(1000, cts.Token);
            }
        }
        catch (TaskCanceledException)
        {
            return;
        }

        SendResetButton.Text = "Send reset link";
        SendResetButton.Opacity = 1;
        SendResetButton.IsEnabled = true;
    }

    private async void BackToLogin(object? sender, EventArgs e) => await Navigation.PopAsync();

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    private async void ContactUs(object? sender, TappedEventArgs e)
    {
        await ToastView.ShowInfoAsync("Please contact your administrator.");
    }
}