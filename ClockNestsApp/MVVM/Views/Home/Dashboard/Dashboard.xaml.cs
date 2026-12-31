using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.ViewModels.MobileAppViewModels;
using ClockNestsApp.MVVM.ViewModels.OfflineDataViewModels;
using ClockNestsApp.MVVM.Views.Home.LeaveRequest;
using ClockNestsApp.MVVM.Views.Home.OfflineData;
using ClockNestsApp.Services.Account;
using ClockNestsApp.Services.Announcements;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.Shared;
using IconFont.Maui.FontAwesome;
#if ANDROID || IOS
using Plugin.Firebase.CloudMessaging;
#endif
namespace ClockNestsApp.MVVM.Views.Home.Dashboard;

public partial class Dashboard : ContentPage
{
    private const int BreakAllowedMins = 30;   // TODO: read this from your shift data

    private readonly MobileAppLoginDetails _details;
    private readonly AnnouncementService _announcementService;
    private readonly UserContextService _userContextService;
    private readonly MobileAppViewModel _viewModel;
    private readonly BiometricService _biometric;
    private bool _firstLoad = true;
    private bool _skeletonOn;
    private bool _onBreak;
    private bool _busy;

    private DateTime _breakStart;
    private IDispatcherTimer? _breakTimer;

    public Dashboard(DashboardService dashboardService, UserContextService userContextService, AnnouncementService announcementService, BiometricService biometric)
    {
        InitializeComponent();

        _details = userContextService.loggedInUser ?? throw new InvalidOperationException("Dashboard opened without a signed-in session.");
        _userContextService = userContextService;
        _announcementService = announcementService;
        _biometric = biometric;
        _viewModel = new MobileAppViewModel(dashboardService, _details, userContextService);
        EmployeeName.Text = $"Welcome back, {_details.EmployeeName ?? "Employee"}";
        BindingContext = _viewModel;

        UpdateAttendanceUI();
        ApplyPermissions();
    }

    // ---------- Permissions ----------

    private bool Has(MobileAppAccessTypes type) =>
        _userContextService.loggedInUser?.MobileAppAccess?.Any(x => x.Id == (int)type) == true;

    private void ApplyPermissions()
    {
        bool announcements = !Has(MobileAppAccessTypes.HideAnnoucements);
        BellButton.IsVisible = announcements;
        if (!announcements) AnnouncementPanel.IsVisible = false;

        LeaveCard.IsVisible = !Has(MobileAppAccessTypes.HideHolidays);
        BreakCard.IsVisible = !Has(MobileAppAccessTypes.DisableClockInOut);

        WorkWeekTitle.IsVisible = WorkWeekCard.IsVisible = !Has(MobileAppAccessTypes.HideTimesheet);
        NoteTitle.IsVisible = NoteCard.IsVisible = !Has(MobileAppAccessTypes.HideSendNote);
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

        BottomTabBar.Clocked -= OnClocked;
        BottomTabBar.Clocked += OnClocked;

        if (_onBreak) _breakTimer?.Start();
        await UpdatePendingAsync();
        await LoadDashboardAsync();
        await LoadLatestAnnouncementAsync();
        await OfferBiometricAsync();
        await SetupPushAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        BottomTabBar.Clocked -= OnClocked;
        _breakTimer?.Stop();
    }

    // Raised by the bottom bar after a successful clock in or out
    private async void OnClocked()
    {
        await UpdatePendingAsync();
        await LoadDashboardAsync();
    }

    private void UpdateAttendanceUI()
    {
        var currentUser = _userContextService.loggedInUser;
        bool clockedIn = currentUser?.IsClockedIn == true;

        ClockInStatus.Text = clockedIn
            ? currentUser!.ClockInTime?.ToString("hh:mm tt") ?? "Clocked in"
            : "Not clocked in";

        AttendanceTitle.Text = clockedIn ? "You're clocked in" : "Ready to start your day?";

        BottomBar.SetClockedIn(clockedIn);
    }

    private async Task LoadLatestAnnouncementAsync()
    {
        if (Has(MobileAppAccessTypes.HideAnnoucements)) return;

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
            ApplyPermissions();
            SyncBreakUI();

            if (!string.IsNullOrWhiteSpace(_viewModel.ErrorMessage))
                _ = ToastView.ShowErrorAsync(_viewModel.ErrorMessage);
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

    private async Task UpdatePendingAsync()
    {
        try
        {
            var key = _userContextService.loggedInUser is null
                ? null
                : OfflineDataViewModel.OwnerKey(_userContextService);

            var count = (await OfflineDataViewModel.ReadAsync(key)).Count;
            PendingLabel.Text = $"{count} waiting to sync (tap)";
            PendingLabel.IsVisible = count > 0;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private async void OnPendingTapped(object? sender, TappedEventArgs e) => await OpenPageAsync<OfflineDataPage>();

    private async Task LoadEmployeePhotoAsync()
    {
        try
        {
            var photoBytes = await _viewModel.GetEmployeePhotoAsync();

            if (photoBytes is { Length: > 0 })
                Photo.Source = ImageSource.FromStream(() => new MemoryStream(photoBytes));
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

    // ---------- Break ----------

    private bool CanChangeBreak(bool starting)
    {
        if (_firstLoad) return false;

        string? warning =
            Has(MobileAppAccessTypes.DisableClockInOut) ? "Clocking is disabled for your account." :
            _userContextService.loggedInUser?.IsClockedIn != true ? "Clock in before using breaks." :
            starting && _viewModel.IsOnBreak ? "You are already on a break." :
            !starting && !_viewModel.IsOnBreak ? "You are not on a break." :
            null;

        if (warning is null) return true;

        _ = ToastView.ShowWarningAsync(warning);
        SyncBreakUI();
        return false;
    }

    private async void OnStartBreakClicked(object? sender, EventArgs e)
    {
        if (!CanChangeBreak(starting: true)) return;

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
                if (!await _viewModel.SubmitBreakStartAsync())
                {
                    _ = ToastView.ShowAsync("Unable to start break. Please try again.", false);
                    throw new InvalidOperationException("Start break failed.");
                }

                ShowOnBreakUI(_viewModel.LastClockingTime ?? DateTime.Now);
                _ = ToastView.ShowAsync(_viewModel.ClockInMessage, true);
                await UpdatePendingAsync();
            }
        });
    }

    private async void OnEndBreakClicked(object? sender, EventArgs e)
    {
        if (!CanChangeBreak(starting: false)) return;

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
                if (!await _viewModel.SubmitBreakEndAsync())
                {
                    _ = ToastView.ShowAsync("Unable to end break. Please try again.", false);
                    throw new InvalidOperationException("End break failed.");
                }

                ShowReadyUI();
                _ = ToastView.ShowAsync(_viewModel.ClockInMessage, true);
                await UpdatePendingAsync();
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

    // ---------- Navigation ----------

    private async void OnLeaveRequestsTapped(object? sender, TappedEventArgs e)
    {
        if (Has(MobileAppAccessTypes.HideHolidays)) return;
        await OpenPageAsync<LeaveRequestPage>();
    }

    private async void OnAnnouncementsTapped(object? sender, TappedEventArgs e)
    {
        if (Has(MobileAppAccessTypes.HideAnnoucements)) return;
        await OpenPageAsync<ClockNestsApp.MVVM.Views.Announcements.AnnouncementPage>();
    }
    private async void OnWorkflowTapped(object? sender, TappedEventArgs e)
    {
        if (Has(MobileAppAccessTypes.HideWorkflow)) return;
        await OpenPageAsync<ClockNestsApp.MVVM.Views.Home.WorkFlow.WorkFlowPage>();
    }
    private async Task OpenPageAsync<TPage>() where TPage : Page
    {
        if (_busy) return;
        _busy = true;

        try
        {
            var page = Handler!.MauiContext!.Services.GetRequiredService<TPage>();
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

    private void OnViewAllClicked(object? sender, EventArgs e) => OnViewAllTapped(sender, null!);

    private void OnAnnouncementRowTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not VerticalStackLayout row || row.Children[0] is not Label message) return;

        bool expand = message.MaxLines == 1;
        message.LineBreakMode = expand ? LineBreakMode.WordWrap : LineBreakMode.TailTruncation;
        message.MaxLines = expand ? -1 : 1;
    }

    // ---------- Biometric offer (once per user) ----------

    private async Task OfferBiometricAsync()
    {
        try
        {
            if (!await _biometric.ShouldOfferAsync()) return;
            _biometric.MarkAsked();

            bool ok = await ConfirmationView.ShowAsync(new PopupOptions
            {
                Tone = PopupTone.Success,
                Icon = FontAwesomeSolid.Fingerprint,
                Title = "Enable biometric sign-in?",
                Message = "Sign in faster next time. You can change this in More.",
                PrimaryText = "Enable",
                PrimaryIcon = FontAwesomeSolid.Check,
                SecondaryText = "Not now"
            });

            if (ok && await _biometric.EnableAsync())
                _ = ToastView.ShowSuccessAsync("Biometric sign-in is on.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Biometric offer failed: {ex}");
        }
    }

    // ---------- Push ----------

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
            await _announcementService.SendPushTokenAsync(token);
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