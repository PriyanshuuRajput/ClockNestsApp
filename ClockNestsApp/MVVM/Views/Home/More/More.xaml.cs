using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.ViewModels.FaceRegisterViewModels;
using ClockNestsApp.MVVM.Views.Home.FaceRegister;
using ClockNestsApp.Services.Account;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.FaceRecognition;
using ClockNestsApp.Services.Shared;
using IconFont.Maui.FontAwesome;
using MVVM.Views.Account;

namespace ClockNestsApp.MVVM.Views.Home.More;

public partial class More : ContentPage
{
    private readonly DashboardService _dashboardService;
    private readonly UserContextService _userContextService;
    private readonly FaceService _faceService;

    public More(DashboardService dashboardService, UserContextService userContextService, FaceService faceService)
    {
        InitializeComponent();
        _dashboardService = dashboardService;
        _userContextService = userContextService;
        _faceService = faceService;
        FaceRegisterMenu.Clicked += FaceRegisterMenu_Clicked;
        SignOutMenu.Clicked += OnSignOutClicked;
    }


    private async void FaceRegisterMenu_Clicked(object? sender, EventArgs e)
    {
        try
        {
            var details = _userContextService.loggedInUser;
            if (details == null || details.EmployeeId == 0)
            {
                _ = ToastView.ShowErrorAsync("No logged-in user found.");
                return;
            }

            var employeeId = details.EmployeeId;
            if (employeeId <= 0)
            {
                _ = ToastView.ShowErrorAsync("Invalid employee ID.");
                return;
            }
            var faceRegisterViewModel = new FaceRegisterViewModel(_dashboardService, _userContextService, details, _faceService);
            var page = new FaceRegisterPage(faceRegisterViewModel, async () =>
            {
                await Navigation.PopModalAsync();
                _ = ToastView.ShowSuccessAsync("Face registration completed successfully.");
            },
            async () =>
            {
                await Navigation.PopModalAsync();
                _ = ToastView.ShowInfoAsync("Face registration was cancelled.");
            });

            await Navigation.PushModalAsync(page);
        }
        catch (Exception ex)
        {
            _ = ToastView.ShowErrorAsync($"An error occurred: {ex.Message}");
        }
    }

    private async void OnSignOutClicked(object? sender, EventArgs e)
    {
        try
        {
            bool ok = await ConfirmationView.ShowAsync(new PopupOptions
            {
                Tone = PopupTone.Danger,
                Icon = FontAwesomeSolid.ArrowRightFromBracket,
                Title = "Sign out of ClockNests?",
                Message = $"{EmployeeName.Text} · You'll need to sign in again to check in.",
                PrimaryText = "Sign out",
                PrimaryIcon = FontAwesomeSolid.ArrowRightFromBracket,
                SecondaryText = "Stay signed in"
            });
            if (!ok) return;
            BottomBar.SetClockedIn(false);
            var services = Application.Current!.Handler!.MauiContext!.Services;
            services.GetRequiredService<AuthService>().Logout();

            var loginPage = services.GetRequiredService<Login>();
            #if ANDROID
                        Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.SetBackgroundDrawable(
                            new Android.Graphics.Drawables.ColorDrawable(Android.Graphics.Color.ParseColor("#0B2A43")));
            #endif
            Application.Current!.Windows[0].Page = new NavigationPage(loginPage);
        }
        catch (Exception ex)
        {
            _ = ToastView.ShowErrorAsync($"Couldn't sign out: {ex.Message}");
        }
    }
}