using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.ViewModels.MobileAppViewModels;
using ClockNestsApp.Services.Dashboard;

namespace ClockNestsApp.MVVM.Views.Home.Dashboard;

public partial class Dashboard : ContentPage
{
    private readonly MobileAppLoginDetails _details;
    private readonly User? _user;
    private readonly DashboardService _dashboardService;
    private readonly MobileAppViewModel _viewModel;
    private bool _firstLoad = true;
    private bool _skeletonOn;
    public Dashboard(MobileAppLoginDetails details, User? user, DashboardService dashboardService)
    {
        InitializeComponent();
        BottomBar.ClockInTapped += OnClockInTapped;
        _details = details;
        _user = user;
        _dashboardService = dashboardService;
        _viewModel = new MobileAppViewModel(dashboardService, details);
        EmployeeName.Text = $"Welcome back, {_details.EmployeeName ?? "Employee"}";
        BindingContext = _viewModel;

        var employee = details.OtherEmployees?.FirstOrDefault(e => e.Id == user?.EmployeeId);

        if (employee?.EmployeePhoto?.Photo is { Length: > 0 } photoBytes)
        {
            Photo.Source = ImageSource.FromStream(
                () => new MemoryStream(photoBytes));
        }

        UpdateAttendanceUI();
    }

    private void StartSkeleton()
    {
        _skeletonOn = true;
        SkeletonLayer.IsVisible = true;
        MainContent.IsVisible = false;
        _ = PulseSkeletonAsync();
    }

    private void StopSkeleton()
    {
        _skeletonOn = false;
        SkeletonLayer.IsVisible = false;
        SkeletonLayer.Opacity = 1;
        MainContent.IsVisible = true;
    }

    private async Task PulseSkeletonAsync()
    {
        while (_skeletonOn)
        {
            await SkeletonLayer.FadeToAsync(0.45, 700, Easing.SinInOut);
            if (!_skeletonOn) break;
            await SkeletonLayer.FadeToAsync(1, 700, Easing.SinInOut);
        }
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadDashboardAsync();
    }

    private void UpdateAttendanceUI()
    {
        ClockInStatus.Text = _details.IsClockedIn
            ? _details.ClockInTime?.ToString("hh:mm tt") ?? "Clocked in"
            : "Not clocked in";

        AttendanceTitle.Text = _details.IsClockedIn
            ? "You're clocked in"
            : "Ready to start your day?";

        BottomBar.SetClockedIn(_details.IsClockedIn);
    }

    private async Task LoadDashboardAsync()
    {
        bool showSkeleton = _firstLoad;
        if (showSkeleton) StartSkeleton();

        try
        {
            await Task.WhenAll(
                _viewModel.LoadDashboardAsync(),
                LoadEmployeePhotoAsync());

            if (!string.IsNullOrWhiteSpace(_viewModel.ErrorMessage))
            {
                await DisplayAlertAsync("Dashboard Error", _viewModel.ErrorMessage, "OK");
                return;
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", ex.Message, "OK");
        }
        finally
        {
            if (showSkeleton)
            {
                _firstLoad = false;
                StopSkeleton();
            }
        }
    }
    private async Task LoadEmployeePhotoAsync()
    {
        try
        {
            var photoBytes = await _viewModel.GetEmployeePhotoAsync();

            if (photoBytes is { Length: > 0 })
            {
                Photo.Source = ImageSource.FromStream(() => new MemoryStream(photoBytes));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Employee photo error: {ex.Message}");
        }
    }
    private async void OnDashboardRefresh(object sender, EventArgs e)
    {
        try
        {
            await LoadDashboardAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Refresh Failed", ex.Message, "OK");
        }
        finally
        {
            DashboardRefreshView.IsRefreshing = false;
        }
    }
    private async void OnClockInTapped(object? sender, EventArgs e)
    {
        if (_viewModel.IsClockInLoading)
            return;

        bool wasClockedIn = _details.IsClockedIn;

        if (wasClockedIn)
        {
            bool confirm = await DisplayAlertAsync("Clock out", "Do you want to clock out now?", "Yes", "Cancel");
            if (!confirm) return;
        }

        bool success = false;
        string? message = null;

        try
        {
            await BottomBar.ShowLoadingAsync();

            success = wasClockedIn
                ? await _viewModel.SubmitClockOutAsync()
                : await _viewModel.SubmitClockInAsync();

            message = _viewModel.ClockInMessage;

            if (success)
                UpdateAttendanceUI();   // label, button aur FAB state yahin se update
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            message = ex.Message;
        }
        finally
        {
            await Task.WhenAll(
                BottomBar.ShowResultAsync(success),
                ShowToastAsync(message, success));
        }
    }

    private async Task ShowToastAsync(string? message, bool success)
    {
        StatusToastLabel.Text = message ?? (success ? "Done" : "Something went wrong");
        StatusToast.BackgroundColor = Color.FromArgb(success ? "#2EAD6B" : "#D64545");

        StatusToast.TranslationY = -20;
        StatusToast.IsVisible = true;
        await Task.WhenAll(
            StatusToast.FadeToAsync(1, 200),
            StatusToast.TranslateToAsync(0, 0, 200, Easing.CubicOut));

        await Task.Delay(2200);

        await StatusToast.FadeToAsync(0, 200);
        StatusToast.IsVisible = false;
    }

}
