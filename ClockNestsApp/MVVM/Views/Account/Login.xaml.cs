using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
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
                Application.Current!.Windows[0].Page =new NavigationPage(new ClockNestsApp.MVVM.Views.Home.Dashboard.Dashboard());
            }
        }
        finally
        {
            SignInButton.IsEnabled = true;
        }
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
