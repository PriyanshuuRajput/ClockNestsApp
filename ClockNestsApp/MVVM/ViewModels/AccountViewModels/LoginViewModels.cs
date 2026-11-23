using ClockNestsApp.MVVM.Models.AccountModels;
using ClockNestsApp.Services.Account;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClockNestsApp.MVVM.ViewModels.AccountViewModels;

public partial class LoginViewModels : ObservableObject
{
    private readonly AuthService _authService;

    public LoginViewModels(AuthService authService) => _authService = authService;

    [ObservableProperty] private string username = string.Empty;
    [ObservableProperty] private string password = string.Empty;
    [ObservableProperty] private bool isBusy;

    public async Task<LoginResult> LoginAsync()
    {
        if (IsBusy)
            return Fail("Login is already in progress. Please wait.");

        try
        {
            IsBusy = true;
            return await _authService.LoginAsync(this);
        }
        catch (HttpRequestException)
        {
            return Fail("Can't reach the server. Check your connection and try again.");
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return Fail("Something went wrong. Please try again.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static LoginResult Fail(string message) => new()
    {
        Success = false,
        ErrorMessage = message
    };
}