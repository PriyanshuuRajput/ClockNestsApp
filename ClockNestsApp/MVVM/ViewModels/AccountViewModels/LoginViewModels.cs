using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models.AccountModels;
using ClockNestsApp.Services.Account;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClockNestsApp.MVVM.ViewModels.AccountViewModels;

public partial class LoginViewModels : ObservableObject
{
    private readonly AuthService _authService;

    public LoginViewModels(AuthService authService)
    {
        _authService = authService;
    }

    [ObservableProperty]
    private string username = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private string successMessage = string.Empty;

    [ObservableProperty]
    private bool hasSuccess;

    [ObservableProperty]
    private bool hasError;

    [ObservableProperty]
    private bool isBusy;

    public async Task<LoginResult> LoginAsync()
    {
        HasError = false;
        HasSuccess = false;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Username))
        {
            ErrorMessage = "Please enter your email.";
            HasError = true;

            return new LoginResult
            {
                Success = false,
                ErrorMessage = ErrorMessage
            };
        }

        if (string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Please enter your password.";
            HasError = true;

            return new LoginResult
            {
                Success = false,
                ErrorMessage = ErrorMessage
            };
        }

        if (IsBusy)
        {
            const string msg = "Login is already in progress. Please wait.";
            await ToastView.ShowErrorAsync(msg);

            return new LoginResult
            {
                Success = false,
                ErrorMessage = msg
            };
        }

        try
        {
            IsBusy = true;

            var result = await _authService.LoginAsync(this);

            if (result.Success)
            {
                await ToastView.ShowSuccessAsync("Login successful!");
                HasSuccess = true;
            }
            else
            {
                ErrorMessage = "Login failed. Please check your credentials.";
                await ToastView.ShowErrorAsync(ErrorMessage);
                HasError = true;
            }

            return result;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            ErrorMessage = "Unable to connect to server. Please try again.";
            await ToastView.ShowErrorAsync(ErrorMessage);
            HasError = true;
            return new LoginResult
            {
                Success = false,
                ErrorMessage = ErrorMessage
            };
        }
        finally
        {
            IsBusy = false;
        }
    }
}
