using Microsoft.Maui.Controls.Shapes;

namespace ClockNestsApp.Controls;

public enum ToastType
{
    Success,
    Error,
    Warning,
    Info
}

public partial class ToastView : ContentView
{
    private const string HeightAnimationName = "ToastHeight";
    private const double MaxToastWidth = 420;

    // Outline icons drawn on a 24x24 grid, so no icon font is needed.
    private const string CircleData = "M3,12 A9,9 0 1 0 21,12 A9,9 0 1 0 3,12 ";
    private const string SuccessIcon = CircleData + "M9,12 L11,14 L15,10";
    private const string ErrorIcon = CircleData + "M10,10 L14,14 M14,10 L10,14";
    private const string WarningIcon = "M10.4,3.6 L2.3,17.1 A1.9,1.9 0 0 0 3.9,20 L20.1,20 A1.9,1.9 0 0 0 21.7,17.1 L13.6,3.6 A1.9,1.9 0 0 0 10.4,3.6 Z M12,9 L12,13 M12,16.5 L12,16.6";
    private const string InfoIcon = CircleData + "M12,8 L12,8.1 M11,12 L12,12 L12,16 L13,16";

    private static ToastView? _current;
    public static bool IsReady => _current is not null;
    private CancellationTokenSource? _cts;
    private Page? _hostPage;

    public ToastView()
    {
        InitializeComponent();
    }

    public static Task ShowSuccessAsync(string message, string? title = null) => ShowAsync(message, ToastType.Success, title: title);
    public static Task ShowErrorAsync(string message, string? title = null) => ShowAsync(message, ToastType.Error, title: title);
    public static Task ShowWarningAsync(string message, string? title = null) => ShowAsync(message, ToastType.Warning, title: title);
    public static Task ShowInfoAsync(string message, string? title = null) => ShowAsync(message, ToastType.Info, title: title);

    public static Task ShowAsync(string? message, bool success, int? durationMs = null, string? title = null) =>
        ShowAsync(message, success ? ToastType.Success : ToastType.Error, durationMs, title);

    public static Task ShowAsync(string? message, ToastType type, int? durationMs = null, string? title = null)
    {
        var toast = _current;
        if (toast is null)
            return Task.CompletedTask;

        int duration = durationMs ?? (type == ToastType.Success ? 3500 : 5000);
        return MainThread.InvokeOnMainThreadAsync(() => toast.ShowInternalAsync(message, title, type, duration));
    }
    public static Task ShowNotificationAsync(string? title, string? message, string? dateText = null, int durationMs = 6000)
    {
        var toast = _current;
        if (toast is null)
            return Task.CompletedTask;

        return MainThread.InvokeOnMainThreadAsync(() =>
            toast.ShowInternalAsync(message, title, ToastType.Info, durationMs, dateText, useLogo: true));
    }
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();

        if (Handler is not null)
        {
            _hostPage = FindParentPage();
            if (_hostPage is not null)
                _hostPage.Appearing += OnHostPageAppearing;

            _current = this;
        }
        else
        {
            if (_hostPage is not null)
                _hostPage.Appearing -= OnHostPageAppearing;
            _hostPage = null;

            if (ReferenceEquals(_current, this))
                _current = null;

            _cts?.Cancel();
        }
    }

    private void OnHostPageAppearing(object? sender, EventArgs e) => _current = this;

    private Page? FindParentPage()
    {
        Element? e = this;
        while (e is not null && e is not Page)
            e = e.Parent;
        return e as Page;
    }

    private async Task ShowInternalAsync(string? message, string? title, ToastType type, int durationMs, string? dateText = null, bool useLogo = false)
    {
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();

        var (accent, icon) = type switch
        {
            ToastType.Success => (Color.FromArgb("#159568"), SuccessIcon),
            ToastType.Error => (Color.FromArgb("#E24B4A"), ErrorIcon),
            ToastType.Warning => (Color.FromArgb("#E49A24"), WarningIcon),
            _ => (Color.FromArgb("#168FAE"), InfoIcon)
        };

        if (useLogo)
            accent = Color.FromArgb("#29C3E5");

        LogoImage.IsVisible = useLogo;
        IconPath.IsVisible = !useLogo;
        ToastDateLabel.Text = dateText ?? string.Empty;
        ToastDateLabel.IsVisible = useLogo && !string.IsNullOrWhiteSpace(dateText);

        bool hasTitle = !string.IsNullOrWhiteSpace(title);
        bool hasMessage = !string.IsNullOrWhiteSpace(message);

        // With no title, the message takes the title line on its own.
        string heading = hasTitle ? title!
            : hasMessage ? message!
            : type == ToastType.Success ? "Done" : "Something went wrong";
        string detail = hasTitle && hasMessage ? message! : string.Empty;

        ToastTitleLabel.Text = heading;
        ToastMessageLabel.Text = detail;
        ToastMessageLabel.IsVisible = detail.Length > 0;

        AccentBar.Color = accent;
        CountdownBar.Color = accent;
        IconPath.Stroke = new SolidColorBrush(accent);
        IconPath.Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(icon)!;

        SemanticScreenReader.Announce(detail.Length > 0 ? $"{heading}. {detail}" : heading);

        Toast.CancelAnimations();
        CountdownBar.CancelAnimations();
        this.AbortAnimation(HeightAnimationName);

        CountdownBar.ScaleX = 1;
        Toast.IsVisible = true;
        if (Toast.Opacity <= 0)
            Toast.TranslationY = -20;

        double targetHeight = MeasureTargetHeight();

        await Task.WhenAll(
            Toast.FadeToAsync(1, 200),
            Toast.TranslateToAsync(0, 0, 220, Easing.CubicOut),
            AnimateHeightAsync(targetHeight, 220, Easing.CubicOut));

        if (cts.IsCancellationRequested)
            return;

        // Not awaited: Task.Delay below controls how long the toast stays.
        _ = CountdownBar.ScaleXToAsync(0, (uint)Math.Max(0, durationMs), Easing.Linear);

        try
        {
            await Task.Delay(durationMs, cts.Token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        await HideAsync(cts.Token);
    }

    private async Task HideAsync(CancellationToken token)
    {
        await Task.WhenAll(
            Toast.FadeToAsync(0, 180),
            Toast.TranslateToAsync(0, -20, 180, Easing.CubicIn),
            AnimateHeightAsync(0, 200, Easing.CubicIn));

        if (token.IsCancellationRequested)
            return;

        Toast.IsVisible = false;
    }

    private async Task DismissAsync()
    {
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();

        Toast.CancelAnimations();
        CountdownBar.CancelAnimations();
        this.AbortAnimation(HeightAnimationName);

        await HideAsync(cts.Token);
    }

    private async void OnCloseClicked(object? sender, EventArgs e) => await DismissAsync();

    private async void OnSwiped(object? sender, SwipedEventArgs e) => await DismissAsync();

    private double MeasureTargetHeight()
    {
        double available = Width > 0
            ? Width
            : DeviceDisplay.MainDisplayInfo.Width / DeviceDisplay.MainDisplayInfo.Density;

        double toastWidth = Math.Min(available - Padding.HorizontalThickness, MaxToastWidth);
        Toast.WidthRequest = toastWidth;

        double toastHeight = Toast.Measure(toastWidth, double.PositiveInfinity).Height;
        return Math.Ceiling(toastHeight + Padding.VerticalThickness);
    }

    private Task AnimateHeightAsync(double to, uint durationMs, Easing easing)
    {
        double from = HeightRequest < 0 ? 0 : HeightRequest;
        var tcs = new TaskCompletionSource<bool>();

        this.Animate(
            HeightAnimationName,
            v => HeightRequest = v,
            from,
            to,
            length: durationMs,
            easing: easing,
            finished: (_, cancelled) => tcs.TrySetResult(!cancelled));

        return tcs.Task;
    }
}