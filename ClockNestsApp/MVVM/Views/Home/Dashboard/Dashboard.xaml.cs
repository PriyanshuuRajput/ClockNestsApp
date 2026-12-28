using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.Models.RingfencedCostCentreModels;
using ClockNestsApp.MVVM.ViewModels.FaceRegisterViewModels;
using ClockNestsApp.MVVM.ViewModels.MobileAppViewModels;
using ClockNestsApp.MVVM.Views.Announcements;
using ClockNestsApp.MVVM.Views.Home.FaceRegister;
using ClockNestsApp.MVVM.Views.Home.LeaveRequest;
using ClockNestsApp.Services.Announcements;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.FaceRecognition;
using ClockNestsApp.Services.Shared;
using IconFont.Maui.FontAwesome;
using Microsoft.Maui.Graphics.Platform;
#if ANDROID || IOS
using Plugin.Firebase.CloudMessaging;
#endif
namespace ClockNestsApp.MVVM.Views.Home.Dashboard;

public partial class Dashboard : ContentPage
{
    private const int BreakAllowedMins = 30;   // TODO: read this from your shift data

    private readonly MobileAppLoginDetails _details;
    private readonly User? _user;
    private readonly DashboardService _dashboardService;
    private readonly AnnouncementService _announcementService;
    private readonly UserContextService _userContextService;
    private readonly FaceService _faceService;
    private readonly MobileAppViewModel _viewModel;
    private bool _firstLoad = true;
    private bool _skeletonOn;
    private bool _onBreak;
    private bool _busy;
    private bool _breakPending;

    private DateTime _breakStart;
    private IDispatcherTimer? _breakTimer;

    public Dashboard(DashboardService dashboardService, UserContextService userContextService, FaceService faceService, AnnouncementService announcementService)
    {
        InitializeComponent();
        BottomBar.ClockInTapped += OnClockInTapped;

        _details = userContextService.loggedInUser ?? throw new InvalidOperationException("Dashboard opened without a signed-in session.");
        _user = userContextService.CurrentEmployee;
        _userContextService = userContextService;
        _dashboardService = dashboardService;
        _faceService = faceService;
        _announcementService = announcementService;
        _viewModel = new MobileAppViewModel(dashboardService, _details, userContextService);
        EmployeeName.Text = $"Welcome back, {_details.EmployeeName ?? "Employee"}";
        BindingContext = _viewModel;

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
        SkeletonLayer.CancelAnimations();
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
        if (_onBreak) _breakTimer?.Start();
        await LoadDashboardAsync();
        await LoadLatestAnnouncementAsync();
        await SetupPushAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _breakTimer?.Stop();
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
    private async Task LoadLatestAnnouncementAsync()
    {
        try
        {
            var data = await _announcementService.GetAnnouncementsAsync();
            var count = data.EmployeeAnnouncements?.Count() ?? 0;

            AnnouncementCount.Text = count > 9 ? "9+" : count.ToString();
            AnnouncementBadge.IsVisible = count > 0;

            BindableLayout.SetItemsSource(LatestList,
                data.EmployeeAnnouncements?.OrderByDescending(x => x.CreatedDate).Take(3).ToList());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Announcement count failed: {ex}");
            AnnouncementBadge.IsVisible = false;
        }
    }
    private async Task LoadDashboardAsync()
    {
        bool showSkeleton = _firstLoad;
        if (showSkeleton) StartSkeleton();

        try
        {
            await Task.WhenAll(_viewModel.LoadDashboardAsync(), LoadEmployeePhotoAsync());
            UpdateAttendanceUI();
            SyncBreakUI();

            if (!string.IsNullOrWhiteSpace(_viewModel.ErrorMessage))
            {
                _ = ToastView.ShowErrorAsync(_viewModel.ErrorMessage);
                return;
            }

            // TODO: restore break state if your API returns it, e.g.
            // if (_viewModel.BreakStartTime is DateTime started && !_onBreak) ShowOnBreakUI(started);
        }
        catch (Exception ex)
        {
            _ = ToastView.ShowErrorAsync(ex.Message);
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

    private async void OnDashboardRefresh(object? sender, EventArgs e)
    {
        try
        {
            await LoadDashboardAsync();
            await LoadLatestAnnouncementAsync();
        }
        catch (Exception ex)
        {
            _ = ToastView.ShowErrorAsync(ex.Message);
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
            _ = ToastView.ShowErrorAsync($"{ex.GetType().Name}: {ex.Message}");
        }
    }

    private async Task OnClockInTappedCoreAsync()
    {
        if (_firstLoad || _viewModel.IsLoading || _viewModel.IsClockInLoading)
            return;

        bool wasClockedIn = _userContextService.loggedInUser?.IsClockedIn == true;

        if (wasClockedIn)
        {
            if (_onBreak)
            {
                _ = ToastView.ShowWarningAsync("End your break before clocking out.");
                return;
            }

            // Confirm dialog stays as an alert: a toast can't show Yes/Cancel buttons
            bool confirm = await DisplayAlertAsync("Clock out", "Do you want to clock out now?", "Yes", "Cancel");
            if (!confirm) return;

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
            _ = ToastView.ShowWarningAsync($"A face photo is required to {actionName}.");
            return (false, null, false);
        }

        // Show feedback right away so the screen doesn't look idle during verification
        await BottomBar.ShowLoadingAsync();

        var (ok, _, error) = await _faceService.VerifyAsync(_userContextService.loggedInUser?.EmployeeId ?? 0, photo);
        if (!ok)
        {
            _ = ToastView.ShowErrorAsync(error ?? "Face verification failed.");
            await BottomBar.ShowResultAsync(false);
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
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            message = ex.Message;
        }

        if (result == MobileAppViewModel.ClockInResult.NeedsCostCentre)
        {
            await BottomBar.ShowResultAsync(false);
            CostCentreList.SelectedItem = null;
            CostCentreOverlay.IsVisible = true;
            return;
        }

        bool success = result == MobileAppViewModel.ClockInResult.Success;

        if (success)
        {
            // Update the in-memory session right away so the UI doesn't wait for a restart
            var user = _userContextService.loggedInUser;
            if (user != null && clockingIn.HasValue)
            {
                user.IsClockedIn = clockingIn.Value;
                user.ClockInTime = clockingIn.Value ? DateTime.Now : null;
            }

            UpdateAttendanceUI();
        }

        _ = ToastView.ShowAsync(message, success);   // don't await: it completes only after the toast hides
        await BottomBar.ShowResultAsync(success);

        if (!success) return;

        // A failed refresh must not replace the clock-in result shown above
        try
        {
            await _viewModel.LoadDashboardAsync();
            UpdateAttendanceUI();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Refresh after clocking failed: {ex}");
        }
    }

    // ---------- Break ----------

    private async void OnStartBreakClicked(object? sender, EventArgs e) => await StartBreakAsync();

    private async void OnEndBreakClicked(object? sender, EventArgs e) => await EndBreakAsync();

    private bool ClockingDisabled => _details.MobileAppAccess?.Any(x => x.Id == (int)MobileAppAccessTypes.DisableClockInOut) == true;

    private async Task ConfirmBreakAsync(Button button, string title, string question, Func<Task> action)
    {
        if (_busy || _breakPending || _firstLoad) return;

        if (ClockingDisabled)
        {
            _ = ToastView.ShowWarningAsync("Clocking is disabled for your account.");
            return;
        }

        if (_userContextService.loggedInUser?.IsClockedIn != true)
        {
            _ = ToastView.ShowWarningAsync("Clock in before using breaks.");
            return;
        }

        bool starting = ReferenceEquals(button, StartBreakButton);

        if (starting && _viewModel.IsOnBreak)
        {
            _ = ToastView.ShowWarningAsync("You are already on a break.");
            SyncBreakUI();
            return;
        }

        if (!starting && !_viewModel.IsOnBreak)
        {
            _ = ToastView.ShowWarningAsync("You are not on a break.");
            SyncBreakUI();
            return;
        }
        _breakPending = true;
        button.IsEnabled = false;

        try
        {
            if (await DisplayAlertAsync(title, question, "Yes", "Cancel"))
                await action();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _ = ToastView.ShowErrorAsync(ex.Message);
        }
        finally
        {
            _breakPending = false;
            button.IsEnabled = true;
        }
    }
    private async Task StartBreakAsync()
    {
        await ConfirmationView.ShowAsync(new PopupOptions
        {
            Tone = PopupTone.Warning,
            Icon = FontAwesomeSolid.CirclePause,
            Title = "Start Break?",
            Message = "Are you sure you want to start your break?",
            PrimaryText = "Start Break",
            PrimaryIcon = FontAwesomeSolid.Play,
            SecondaryText = "Cancel",

            OnPrimary = async () =>
            {
                bool ok = await _viewModel.SubmitBreakStartAsync();

                if (!ok)
                {
                    _ = ToastView.ShowAsync("Unable to start break. Please try again.", false);
                    throw new InvalidOperationException("Start break failed.");
                }

                ShowOnBreakUI(_viewModel.LastClockingTime ?? DateTime.Now);
                _ = ToastView.ShowAsync(_viewModel.ClockInMessage, true);
            }
        });
    }

    private async Task EndBreakAsync()
    {
        await ConfirmationView.ShowAsync(new PopupOptions
        {
            Tone = PopupTone.Success,
            Icon = FontAwesomeSolid.CircleCheck,
            Title = "End Break?",
            Message = "Are you ready to resume work?",
            PrimaryText = "End Break",
            PrimaryIcon = FontAwesomeSolid.Check,
            SecondaryText = "Cancel",

            OnPrimary = async () =>
            {
                bool ok = await _viewModel.SubmitBreakEndAsync();

                if (!ok)
                {
                    _ = ToastView.ShowAsync("Unable to end break. Please try again.", false);
                    throw new InvalidOperationException("End break failed.");
                }

                ShowReadyUI();
                _ = ToastView.ShowAsync(_viewModel.ClockInMessage, true);
            }
        });
    }

    private void ShowOnBreakUI(DateTime startedAt)
    {
        _onBreak = true;
        _breakStart = startedAt;

        BreakFill.WidthRequest = 0;
        StartBreakCard.IsVisible = false;
        EndBreakCard.IsVisible = true;
        UpdateBreakProgress();

        _breakTimer?.Stop();
        _breakTimer = Dispatcher.CreateTimer();
        _breakTimer.Interval = TimeSpan.FromSeconds(1);
        _breakTimer.Tick += (s, e) => UpdateBreakProgress();
        _breakTimer.Start();
    }
    private void SyncBreakUI()
    {
        if (_viewModel.IsOnBreak && _viewModel.BreakStartLocal is DateTime started)
        {
            if (!_onBreak || _breakStart != started) ShowOnBreakUI(started);
        }
        else if (_onBreak)
        {
            ShowReadyUI();
        }
    }
    private void UpdateBreakProgress()
    {
        var elapsed = DateTime.Now - _breakStart;
        BreakTimerLabel.Text = elapsed.ToString(@"hh\:mm\:ss");

        double ratio = Math.Clamp(elapsed.TotalMinutes / BreakAllowedMins, 0, 1);
        BreakFill.WidthRequest = Math.Max(0, EndTrack.Width) * ratio;   // Width is -1 before layout

        int left = (int)Math.Ceiling(BreakAllowedMins - elapsed.TotalMinutes);
        BreakLeftLabel.Text = left >= 0 ? $"{left} min left" : $"{-left} min over";
        BreakLeftLabel.TextColor = Color.FromArgb(left >= 0 ? "#9A6B1F" : "#C23B3A");
    }

    private void ShowReadyUI()
    {
        _onBreak = false;

        _breakTimer?.Stop();
        _breakTimer = null;

        var duration = DateTime.Now - _breakStart;
        EndBreakCard.IsVisible = false;
        StartBreakCard.IsVisible = true;
        BreakSub.Text = $"Last break: {(int)duration.TotalMinutes} min";
    }

    // ---------- Cost centre ----------

    private async void OnCostCentreSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not RingfencedCostCentre cc) return;

        CostCentreOverlay.IsVisible = false;

        try
        {
            await RunClockingAsync(() => _viewModel.ClockInAtCostCentreAsync(cc), clockingIn: true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _ = ToastView.ShowErrorAsync(ex.Message);
        }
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

        var vm = new FaceRegisterViewModel(_dashboardService, _userContextService, _details, _faceService);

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

    // ---------- Profile photo overlay ----------

    private void OnPhotoTapped(object? sender, TappedEventArgs e)
    {
        ProfilePhotoLarge.Source = Photo.Source;
        ProfileOverlay.Opacity = 0;
        ProfileOverlay.IsVisible = true;
        _ = ProfileOverlay.FadeToAsync(1, 150);
    }

    private async void OnProfileOverlayClose(object? sender, TappedEventArgs e)
    {
        await ProfileOverlay.FadeToAsync(0, 120);
        ProfileOverlay.IsVisible = false;
    }

    private async void OnLeaveRequestsTapped(object? sender, TappedEventArgs e)
    {
        if (_busy) return;
        _busy = true;

        try
        {
            var page = Handler!.MauiContext!.Services.GetRequiredService<LeaveRequestPage>();
            await Navigation.PushAsync(page);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _ = ToastView.ShowErrorAsync(ex.Message);
        }
        finally
        {
            _busy = false;
        }
    }
    // ---------- Announcements in header ----------

    private void OnBellTapped(object? sender, TappedEventArgs e) =>
        AnnouncementPanel.IsVisible = !AnnouncementPanel.IsVisible;

    private void OnViewAllTapped(object? sender, TappedEventArgs e)
    {
        AnnouncementPanel.IsVisible = false;
        OnAnnouncementsTapped(this, e);
    }

    private void OnAnnouncementRowTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not VerticalStackLayout row || row.Children[0] is not Label message) return;

        bool expand = message.MaxLines == 1;
        message.LineBreakMode = expand ? LineBreakMode.WordWrap : LineBreakMode.TailTruncation;
        message.MaxLines = expand ? -1 : 1;
    }

    private async void OnAnnouncementsTapped(object? sender, TappedEventArgs e)
    {
        if (_busy) return;
        _busy = true;

        try
        {
            var page = Handler!.MauiContext!.Services
                .GetRequiredService<ClockNestsApp.MVVM.Views.Announcements.AnnouncementPage>();
            await Navigation.PushAsync(page);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _ = ToastView.ShowErrorAsync(ex.Message);
        }
        finally
        {
            _busy = false;
        }
    }
    private async Task SetupPushAsync()
    {
#if ANDROID || IOS
        try
        {
            var messaging = CrossFirebaseCloudMessaging.Current;
            messaging.NotificationTapped -= OnNotificationTapped;
            messaging.NotificationTapped += OnNotificationTapped;

            await messaging.CheckIfValidAsync();
            var token = await messaging.GetTokenAsync();
            System.Diagnostics.Debug.WriteLine($"FCM TOKEN: {token}");

            await _announcementService.SendPushTokenAsync(token);
            System.Diagnostics.Debug.WriteLine("TOKEN SENT");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"PUSH FAILED: {ex}");
        }
#endif
    }

#if ANDROID || IOS
    private void OnNotificationTapped(object? sender,
        Plugin.Firebase.CloudMessaging.EventArgs.FCMNotificationTappedEventArgs e) =>
        MainThread.BeginInvokeOnMainThread(() => OnAnnouncementsTapped(this, null!));
#endif
}