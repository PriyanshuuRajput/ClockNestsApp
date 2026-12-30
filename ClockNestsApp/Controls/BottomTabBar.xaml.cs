using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.ViewModels.FaceRegisterViewModels;
using ClockNestsApp.MVVM.ViewModels.MobileAppViewModels;
using ClockNestsApp.MVVM.Views.Home.FaceRegister;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.FaceRecognition;
using ClockNestsApp.Services.Shared;
using IconFont.Maui.FontAwesome;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics.Platform;

namespace ClockNestsApp.Controls;

public partial class BottomTabBar : ContentView
{
    static readonly Color Active = Color.FromArgb("#168FAE");
    static readonly Color Inactive = Color.FromArgb("#78899A");

    static readonly Color Teal = Color.FromArgb("#168FAE");
    static readonly Color Green = Color.FromArgb("#2EAD6B");
    static readonly Color Red = Color.FromArgb("#D64545");
    static readonly Color Orange = Color.FromArgb("#E49A24");

    static bool _isClockedIn;
    static bool _clocking;
    static event Action? ClockStateChanged;

    // Raised after a successful clock in or out, so the Dashboard can refresh
    public static event Action? Clocked;

    Page? _page;
    CancellationTokenSource? _pulseCts;
    bool _busy;
    string _selected = "dashboard";

    Color IdleColor => _isClockedIn ? Orange : Teal;

    public static readonly BindableProperty LeaveBadgeCountProperty =
        BindableProperty.Create(nameof(LeaveBadgeCount), typeof(int), typeof(BottomTabBar), 2,
            propertyChanged: (b, _, __) => ((BottomTabBar)b).Refresh());

    public int LeaveBadgeCount
    {
        get => (int)GetValue(LeaveBadgeCountProperty);
        set => SetValue(LeaveBadgeCountProperty, value);
    }

    public BottomTabBar()
    {
        InitializeComponent();

        Loaded += (_, _) =>
        {
            var loc = Shell.Current?.CurrentState?.Location?.ToString() ?? "";
            _selected = loc.Trim('/').Split('/').Last();

            ClockStateChanged -= OnClockStateChanged;
            ClockStateChanged += OnClockStateChanged;

            WatchPage();
            SyncClockState();
            Refresh();
        };

        Unloaded += (_, _) => ClockStateChanged -= OnClockStateChanged;
    }

    // ---------- clock state ----------

    public void SetClockedIn(bool isClockedIn)
    {
        _isClockedIn = isClockedIn;
        ClockStateChanged?.Invoke();
    }

    void OnClockStateChanged() => MainThread.BeginInvokeOnMainThread(ApplyClockState);

    void ApplyClockState()
    {
        ClockInfo.Text = _isClockedIn ? "Clock out" : "Clock in";
        ClockInfo.TextColor = IdleColor;
        FabRing.Fill = new SolidColorBrush(IdleColor);
        if (!_busy) Fab.BackgroundColor = IdleColor;
    }
    bool Has(MobileAppAccessTypes type) =>
    Handler?.MauiContext?.Services.GetService<UserContextService>()?
        .loggedInUser?.MobileAppAccess?.Any(x => x.Id == (int)type) == true;

    void ApplyPermissions()
    {
        TimeRegisterTab.IsVisible = !Has(MobileAppAccessTypes.HideTimesheet);
        LeaveTab.IsVisible = !Has(MobileAppAccessTypes.HideHolidays);

        bool canClock = !Has(MobileAppAccessTypes.DisableClockInOut);
        FabArea.IsVisible = canClock;
        ClockInfo.IsVisible = canClock;
    }
    void SyncClockState()
    {
        var user = Handler?.MauiContext?.Services.GetService<UserContextService>()?.loggedInUser;
        if (user != null) _isClockedIn = user.IsClockedIn == true;
        ApplyClockState();
        ApplyPermissions();
    }

    void OnPageAppearing(object? sender, EventArgs e) => SyncClockState();

    void WatchPage()
    {
        Element? element = Parent;
        while (element is not null and not Page) element = element.Parent;

        if (_page != null) _page.Appearing -= OnPageAppearing;
        _page = element as Page;
        if (_page != null) _page.Appearing += OnPageAppearing;
    }

    // ---------- tabs ----------

    void Refresh()
    {
        var current = _selected is "payroll" or "incidents" ? "more" : _selected;

        var pngTabs = new (string Route, Image Icon, string IconName, Label Text, Ellipse Dot)[]
        {
            ("dashboard",    HomeIcon,         "homeicon",     HomeLabel,         HomeDot),
            ("timeregister", TimeRegisterIcon, "clockicon",    TimeRegisterLabel, TimeRegisterDot),
            ("leave",        LeaveIcon,        "calendaricon", LeaveLabel,        LeaveDot),
        };

        foreach (var t in pngTabs)
        {
            bool on = t.Route == current;
            t.Icon.Source = on ? $"{t.IconName}_active.png" : $"{t.IconName}.png";
            SetTab(t.Text, t.Dot, on);
        }

        bool more = current == "more";
        MoreIcon.Source = new FontImageSource
        {
            FontFamily = FontAwesome.FontFamily,
            Glyph = FontAwesomeSolid.TableCellsLarge,
            Color = more ? Active : Inactive,
            Size = 20
        };
        SetTab(MoreLabel, MoreDot, more);
    }

    static void SetTab(Label text, Ellipse dot, bool on)
    {
        text.TextColor = on ? Active : Inactive;
        text.FontAttributes = on ? FontAttributes.Bold : FontAttributes.None;
        dot.Opacity = on ? 1 : 0;
    }

    static bool _navigating;

    async void OnTabTapped(object? sender, TappedEventArgs e)
    {
        var tab = sender as VerticalStackLayout;
        var route = tab?.ClassId;
        var shell = Shell.Current;

        if (_navigating || string.IsNullOrEmpty(route) || shell is null)
            return;

        var current = shell.CurrentState.Location.OriginalString.TrimEnd('/');
        if (current.EndsWith("/" + route, StringComparison.OrdinalIgnoreCase))
            return;

        _navigating = true;
        try
        {
            if (tab!.Children.FirstOrDefault() is Image icon)
            {
                HapticFeedback.Default.Perform(HapticFeedbackType.Click);
                _ = PressAsync(icon);
            }

            await Task.Yield();
            await shell.GoToAsync($"//{route}", false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("NAV ERROR: " + ex);
        }
        finally
        {
            _navigating = false;
        }
    }

    static async Task PressAsync(Image icon)
    {
        await icon.ScaleToAsync(0.85, 60);
        await icon.ScaleToAsync(1, 100, Easing.SpringOut);
    }

    // ---------- clock in / out (works on any page) ----------

    async void OnFabTapped(object? sender, TappedEventArgs e)
    {
        var services = Handler?.MauiContext?.Services;
        var page = _page ?? Shell.Current?.CurrentPage;
        if (_busy || _clocking || services is null || page is null) return;

        var context = services.GetRequiredService<UserContextService>();
        if (context.loggedInUser is not { } details) return;
        if (Has(MobileAppAccessTypes.DisableClockInOut)) return;
        _clocking = true;
        try
        {
            var dashboard = services.GetRequiredService<DashboardService>();
            var vm = new MobileAppViewModel(dashboard, details, context);

            // Get the latest clock and break state first
            await ShowLoadingAsync();
            await vm.LoadDashboardAsync();
            StopLoading();

            if (!string.IsNullOrWhiteSpace(vm.ErrorMessage))
            {
                _ = ToastView.ShowErrorAsync(vm.ErrorMessage);
                return;
            }

            bool clockingIn = context.loggedInUser?.IsClockedIn != true;

            if (!clockingIn)
            {
                if (vm.IsOnBreak)
                {
                    _ = ToastView.ShowWarningAsync("End your break before clocking out.");
                    return;
                }

                if (!await page.DisplayAlertAsync("Clock out", "Do you want to clock out now?", "Yes", "Cancel"))
                    return;
            }

            byte[]? photo = null;
            bool faceEnabled = details.MobileAppAccess?
                .Any(x => x.Id == (int)MobileAppAccessTypes.EnableFacialRecognitionOnClockIn) == true;

            if (faceEnabled)
            {
                var faces = services.GetRequiredService<FaceService>();
                if (!await EnsureFaceRegisteredAsync(page, dashboard, context, faces, details)) return;

                photo = await CapturePhotoAsync();
                if (photo is null)
                {
                    _ = ToastView.ShowWarningAsync("A face photo is required.");
                    return;
                }

                await ShowLoadingAsync();
                var (ok, _, error) = await faces.VerifyAsync(context.loggedInUser?.EmployeeId ?? 0, photo);
                if (!ok)
                {
                    _ = ToastView.ShowErrorAsync(error ?? "Face verification failed.");
                    await ShowResultAsync(false);
                    return;
                }
                StopLoading();
            }

            await ShowLoadingAsync();
            var result = clockingIn
                ? await vm.SubmitClockInAsync(photo)
                : await vm.SubmitClockOutAsync();

            if (result == MobileAppViewModel.ClockInResult.NeedsCostCentre)
            {
                StopLoading();

                var centres = vm.RingfencedCostCentres.ToList();
                var choice = await page.DisplayActionSheetAsync("Select cost centre", "Cancel", null,
                    centres.Select(c => c.Name).ToArray());

                var centre = centres.FirstOrDefault(c => c.Name == choice);
                if (centre is null) return;

                await ShowLoadingAsync();
                result = await vm.ClockInAtCostCentreAsync(centre);
            }

            bool success = result == MobileAppViewModel.ClockInResult.Success;

            if (success && context.loggedInUser is { } user)
            {
                user.IsClockedIn = clockingIn;
                user.ClockInTime = clockingIn ? DateTime.Now : null;
                SetClockedIn(clockingIn);
            }

            _ = ToastView.ShowAsync(vm.ClockInMessage, success);
            await ShowResultAsync(success);

            if (success) Clocked?.Invoke();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Clocking failed: {ex}");
            StopLoading();
            _ = ToastView.ShowErrorAsync("Couldn't complete clocking. Please try again.");
        }
        finally
        {
            _clocking = false;
        }
    }

    static async Task<bool> EnsureFaceRegisteredAsync(Page page, DashboardService dashboard,
        UserContextService context, FaceService faces, MobileAppLoginDetails details)
    {
        if (details.IsRegisteredForFaceRecognition &&
            await faces.HasTemplateAsync(context.loggedInUser?.EmployeeId ?? 0))
            return true;

        var done = new TaskCompletionSource<bool>();
        var vm = new FaceRegisterViewModel(dashboard, context, details, faces);

        async Task Close(bool registered)
        {
            await page.Navigation.PopModalAsync();
            done.TrySetResult(registered);
        }

        await page.Navigation.PushModalAsync(
            new FaceRegisterPage(vm, async () => await Close(true), async () => await Close(false)));

        return await done.Task;
    }

    static async Task<byte[]?> CapturePhotoAsync()
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported) return null;

            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted) return null;

            var photo = await MediaPicker.Default.CapturePhotoAsync();
            if (photo is null) return null;

            using var stream = await photo.OpenReadAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var original = ms.ToArray();

            try
            {
                using var input = new MemoryStream(original);
                using var image = PlatformImage.FromStream(input);
                using var resized = image.Downsize(800, true);
                return resized.AsBytes(ImageFormat.Jpeg, 0.8f);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Resize failed: {ex}");
                return original;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Capture failed: {ex}");
            return null;
        }
    }

    // ---------- button animation ----------

    public async Task ShowLoadingAsync()
    {
        _busy = true;
        HapticFeedback.Default.Perform(HapticFeedbackType.Click);

        await Fab.ScaleToAsync(0.9, 80);
        await Fab.ScaleToAsync(1, 120, Easing.SpringOut);

        FabIcon.IsVisible = false;
        FabSpinner.IsVisible = true;
        FabSpinner.IsRunning = true;

        _pulseCts = new CancellationTokenSource();
        _ = PulseLoopAsync(_pulseCts.Token);
    }

    public void StopLoading()
    {
        _pulseCts?.Cancel();
        FabRing.Opacity = 0;
        FabSpinner.IsRunning = false;
        FabSpinner.IsVisible = false;
        FabIcon.IsVisible = true;
        _busy = false;
        ApplyClockState();
    }

    async Task PulseLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            FabRing.Scale = 1;
            FabRing.Opacity = 0.35;
            await Task.WhenAll(
                FabRing.ScaleToAsync(1.7, 800, Easing.CubicOut),
                FabRing.FadeToAsync(0, 800));
        }
    }

    public async Task ShowResultAsync(bool success)
    {
        _pulseCts?.Cancel();
        FabRing.Opacity = 0;
        FabSpinner.IsRunning = false;
        FabSpinner.IsVisible = false;

        FabIcon.Source = success ? "checkicon.png" : "fingerprinticon.png";
        FabIcon.IsVisible = true;
        Fab.BackgroundColor = success ? Green : Red;

        HapticFeedback.Default.Perform(HapticFeedbackType.LongPress);

        if (success)
        {
            await FabIcon.ScaleToAsync(1.35, 120, Easing.CubicOut);
            await FabIcon.ScaleToAsync(1, 150, Easing.SpringOut);
        }
        else
        {
            foreach (var x in new double[] { -8, 8, -6, 6, 0 })
                await Fab.TranslateToAsync(x, 0, 50);
        }

        await Task.Delay(1200);

        FabIcon.Source = "fingerprinticon.png";
        _busy = false;
        ApplyClockState();
    }
}