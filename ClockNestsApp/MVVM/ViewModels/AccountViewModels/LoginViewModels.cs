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
    [ObservableProperty] private bool rememberMe;
    [ObservableProperty] private bool isBusy;

    public string VersionInfo => $"Version {AppInfo.Current.VersionString}";

    public Task<bool> HasSavedCredentialsAsync() => _authService.HasSavedCredentialsAsync();

    public async Task<LoginResult> LoginAsync(bool useSavedCredentials = false)
    {
        if (IsBusy)
            return Fail("Login is already in progress. Please wait.");
        var hasInternetConnection = Connectivity.NetworkAccess == NetworkAccess.Internet;
        if (!hasInternetConnection)
            return Fail("Oops! No internet connection. Please check your network settings and try again.");
        try
        {
            IsBusy = true;
            return await _authService.LoginAsync(this, useSavedCredentials);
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

    private static LoginResult Fail(string message) => new() { Success = false, ErrorMessage = message };
}