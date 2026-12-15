using ClockNestsApp.MVVM.Models;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.Models.RingfencedCostCentreModels;
using ClockNestsApp.MVVM.ViewModels.FaceRegisterViewModels;
using ClockNestsApp.MVVM.ViewModels.MobileAppViewModels;
using ClockNestsApp.MVVM.Views.Home.FaceRegister;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.FaceRecognition;
using ClockNestsApp.Services.Shared;
using Microsoft.Maui.Graphics.Platform;

namespace ClockNestsApp.MVVM.Views.Home.Dashboard;

public partial class Dashboard : ContentPage
{
    private readonly MobileAppLoginDetails _details;
    private readonly User? _user;
    private readonly DashboardService _dashboardService;
    private readonly UserContextService _userContextService;
    private readonly FaceService _faceService;
    private readonly MobileAppViewModel _viewModel;
    private bool _firstLoad = true;
    private bool _skeletonOn;
    private bool _onBreak;
    private bool _busy;

    public Dashboard(DashboardService dashboardService, UserContextService userContextService, FaceService faceService)
    {
        InitializeComponent();
        BottomBar.ClockInTapped += OnClockInTapped;

        _details = userContextService.loggedInUser?? throw new InvalidOperationException("Dashboard opened without a signed-in session.");
        _user = userContextService.CurrentEmployee;
        _userContextService = userContextService;
        _dashboardService = dashboardService;
        _faceService = faceService;
        System.Diagnostics.Debug.WriteLine($"LOGIN IsClockedIn={_details.IsClockedIn} ClockInTime={_details.ClockInTime}");
        _viewModel = new MobileAppViewModel(dashboardService, _details, userContextService);
        EmployeeName.Text = $"Welcome back, {_details.EmployeeName ?? "Employee"}";
        BindingContext = _viewModel;

        var employee = _details.OtherEmployees?.FirstOrDefault(e => e.Id == _user?.EmployeeId);

        if (employee?.EmployeePhoto?.Photo is { Length: > 0 } photoBytes)
        {
            Photo.Source = ImageSource.FromStream(() => new MemoryStream(photoBytes));
        }

        UpdateAttendanceUI();
    }

    // ---------- Skeleton ----------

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

    // ---------- Lifecycle / loading ----------

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadDashboardAsync();
    }

    private void UpdateAttendanceUI()
    {
        var currentUser = _userContextService.loggedInUser;
        ClockInStatus.Text = currentUser?.IsClockedIn == true
            ? currentUser.ClockInTime?.ToString("hh:mm tt") ?? "Clocked in"
            : "Not clocked in";

        AttendanceTitle.Text = currentUser?.IsClockedIn == true
            ? "You're clocked in"
            : "Ready to start your day?";

        BottomBar.SetClockedIn(currentUser?.IsClockedIn == true);
    }

    private async Task LoadDashboardAsync()
    {
        bool showSkeleton = _firstLoad;
        if (showSkeleton) StartSkeleton();

        try
        {
            await Task.WhenAll(_viewModel.LoadDashboardAsync(),LoadEmployeePhotoAsync());
            UpdateAttendanceUI();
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

    // ---------- Clock in / out ----------

    private async void OnClockInTapped(object? sender, EventArgs e)
    {
        try
        {
            await OnClockInTappedCoreAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"CLOCK TAP ERROR: {ex}");
            try { await BottomBar.ShowResultAsync(false); } catch { /* ignore */ }
            await DisplayAlertAsync("Error", $"{ex.GetType().Name}: {ex.Message}", "OK");
        }
    }

    private async Task OnClockInTappedCoreAsync()
    {
        if(_firstLoad || _viewModel.IsLoading || _viewModel.IsClockInLoading)
            return;

        bool wasClockedIn = _userContextService.loggedInUser?.IsClockedIn == true;

        if (wasClockedIn)
        {
            bool confirm = await DisplayAlertAsync("Clock out", "Do you want to clock out now?", "Yes", "Cancel");
            if (!confirm) return;

            // Feature 1: face check on clock-out
            var (passedOut, _, loadingShownOut) = await RunFaceCheckAsync("clock out");
            if (!passedOut) return;

            await RunClockingAsync(() => _viewModel.SubmitClockOutAsync(), skipLoading: loadingShownOut, clockingIn: false);
            return;
        }

        var (passedIn, photo, loadingShownIn) = await RunFaceCheckAsync("clock in");
        if (!passedIn) return;

        await RunClockingAsync(() => _viewModel.SubmitClockInAsync(photo), skipLoading: loadingShownIn, clockingIn: true);
    }

    private async Task<(bool Passed, byte[]? Photo, bool LoadingShown)> RunFaceCheckAsync(string actionName)
    {
        if (!FaceEnabled)
            return (true, null, false);

        if (!await EnsureFaceRegisteredAsync())
            return (false, null, false);

        var photo = await CapturePhotoAsync();
        if (photo == null)
        {
            await DisplayAlertAsync("Face photo", $"A face photo is required to {actionName}.", "OK");
            return (false, null, false);
        }

        // Show feedback right away so the screen doesn't look idle during verification
        await BottomBar.ShowLoadingAsync();

        var (ok, score, error) = await _faceService.VerifyAsync(_userContextService.loggedInUser?.EmployeeId ?? 0, photo);
        if (!ok)
        {
            await BottomBar.ShowResultAsync(false);
            await DisplayAlertAsync("Face verification failed", error ?? "Face verification failed.", "OK");
            return (false, photo, true);
        }

        return (true, photo, true);
    }

    private async Task RunClockingAsync(
        Func<Task<MobileAppViewModel.ClockInResult>> action,
        bool skipLoading = false,
        bool? clockingIn = null)
    {
        var result = MobileAppViewModel.ClockInResult.Failed;
        string? message = null;

        try
        {
            if (!skipLoading)
                await BottomBar.ShowLoadingAsync();

            result = await action();
            message = _viewModel.ClockInMessage;

            if (result == MobileAppViewModel.ClockInResult.Success)
            {
                // Update the in-memory session right away so the UI doesn't wait for a restart
                var user = _userContextService.loggedInUser;
                if (user != null && clockingIn.HasValue)
                {
                    user.IsClockedIn = clockingIn.Value;
                    user.ClockInTime = clockingIn.Value ? DateTime.Now : null;
                }

                UpdateAttendanceUI();
                await _viewModel.LoadDashboardAsync();
                UpdateAttendanceUI();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            message = ex.Message;
        }
        finally
        {
            if (result == MobileAppViewModel.ClockInResult.NeedsCostCentre)
            {
                await BottomBar.ShowResultAsync(false);
                CostCentreList.SelectedItem = null;
                CostCentreOverlay.IsVisible = true;
            }
            else
            {
                bool success = result == MobileAppViewModel.ClockInResult.Success;
                _ = ShowToastAsync(message, success);   // don't wait for the toast to fade out
                await BottomBar.ShowResultAsync(success);
            }
        }
    }

    // ---------- Break ----------

    private async void OnBreakClicked(object? sender, EventArgs e)
    {
        if (_busy)
            return;
        _busy = true;
        try
        {
            bool ok = _onBreak
                ? await _viewModel.SubmitBreakEndAsync()
                : await _viewModel.SubmitBreakStartAsync();

            if (!ok)
            {
                await DisplayAlertAsync("Break", "Couldn't save your break. Try again.", "OK");
                return;
            }

            _onBreak = !_onBreak;
            BreakTitle.Text = _onBreak ? "On break" : "Break";
            BreakSub.Text = _onBreak ? $"Started {DateTime.Now:hh:mm tt}" : "Ready when you are";
            BreakButton.Text = _onBreak ? "End" : "Start";
            BreakButton.BackgroundColor = Color.FromArgb(_onBreak ? "#168FAE" : "#E49A24");
        }
        finally
        {
            _busy = false;
        }
    }

    // ---------- Cost centre ----------

    private async void OnCostCentreSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not RingfencedCostCentre cc) return;

        CostCentreOverlay.IsVisible = false;
        await RunClockingAsync(() => _viewModel.ClockInAtCostCentreAsync(cc), clockingIn: true);
    }

    private void OnCostCentreCancel(object? sender, EventArgs e) => CostCentreOverlay.IsVisible = false;

    // ---------- Face ----------

    private bool FaceEnabled =>
        _details.MobileAppAccess?.Any(x => x.Id == (int)MobileAppAccessTypes.EnableFacialRecognitionOnClockIn) == true;


    private async Task<bool> EnsureFaceRegisteredAsync()
    {
        int empId = _userContextService.loggedInUser?.EmployeeId ?? 0;

        if (_details.IsRegisteredForFaceRecognition &&
            await _faceService.HasTemplateAsync(empId))
            return true;

        var tcs = new TaskCompletionSource<bool>();

        var vm = new FaceRegisterViewModel(_dashboardService,_userContextService,_details,_faceService);

        var page = new FaceRegisterPage(vm, async () =>
        {
            await Navigation.PopModalAsync();
            tcs.TrySetResult(true);
        },
        async () =>
        {
            await Navigation.PopModalAsync();
            tcs.TrySetResult(false);
        });

        await Navigation.PushModalAsync(page);

        return await tcs.Task;
    }

    private async Task<byte[]?> CapturePhotoAsync()
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported) return null;

            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted) return null;

            var photo = await MediaPicker.Default.CapturePhotoAsync();
            if (photo == null) return null;

            using var stream = await photo.OpenReadAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var original = ms.ToArray();

            // Shrink before upload: longest side 800px, JPEG 80%.
            // If resizing fails on this platform, fall back to the original photo.
            try
            {
                using var input = new MemoryStream(original);
                using var image = PlatformImage.FromStream(input);
                using var resized = image.Downsize(800, true);
                return resized.AsBytes(ImageFormat.Jpeg, 0.8f);
            }
            catch (Exception resizeEx)
            {
                System.Diagnostics.Debug.WriteLine($"Resize failed: {resizeEx}");
                return original;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Capture failed: {ex}");
            return null;
        }
    }
    private void OnPhotoTapped(object? sender, TappedEventArgs e)
    {
        ProfilePhotoLarge.Source = Photo.Source;   
        ProfileOverlay.Opacity = 0;
        ProfileOverlay.IsVisible = true;
        _ = ProfileOverlay.FadeTo(1, 150);
    }

    private async void OnProfileOverlayClose(object? sender, TappedEventArgs e)
    {
        await ProfileOverlay.FadeTo(0, 120);
        ProfileOverlay.IsVisible = false;
    }
    // ---------- Toast ----------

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