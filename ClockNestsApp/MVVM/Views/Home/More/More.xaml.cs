using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.ViewModels.FaceRegisterViewModels;
using ClockNestsApp.MVVM.Views.Home.FaceRegister;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.FaceRecognition;
using ClockNestsApp.Services.Shared;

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

    private async Task OnSignOutClicked(object? sender, EventArgs e)
    {
        bool ok = await DisplayAlertAsync("Sign out", "Do you want to sign out?", "Sign out", "Cancel");

        if (!ok) return;

        // clear session, then: await Shell.Current.GoToAsync("//login");
    }
}