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

    private static ToastView? _current;

    private CancellationTokenSource? _cts;
    private Page? _hostPage;

    public ToastView()
    {
        InitializeComponent();
    }

    public static Task ShowSuccessAsync(string message) => ShowAsync(message, ToastType.Success);
    public static Task ShowErrorAsync(string message) => ShowAsync(message, ToastType.Error);
    public static Task ShowWarningAsync(string message) => ShowAsync(message, ToastType.Warning);
    public static Task ShowInfoAsync(string message) => ShowAsync(message, ToastType.Info);

    public static Task ShowAsync(string? message, bool success, int? durationMs = null) =>
        ShowAsync(message, success ? ToastType.Success : ToastType.Error, durationMs);

    public static Task ShowAsync(string? message, ToastType type, int? durationMs = null)
    {
        var toast = _current;
        if (toast is null)
            return Task.CompletedTask;

        int duration = durationMs ?? (type == ToastType.Success ? 2500 : 4000);
        return MainThread.InvokeOnMainThreadAsync(() => toast.ShowInternalAsync(message, type, duration));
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

    private async Task ShowInternalAsync(string? message, ToastType type, int durationMs)
    {
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();

        var (accent, glyph) = type switch
        {
            ToastType.Success => (Color.FromArgb("#2EAD6B"), "✓"),
            ToastType.Error => (Color.FromArgb("#D64545"), "✕"),
            ToastType.Warning => (Color.FromArgb("#E8A317"), "!"),
            _ => (Color.FromArgb("#1899B5"), "i")
        };

        string text = string.IsNullOrWhiteSpace(message)
            ? (type == ToastType.Success ? "Done" : "Something went wrong")
            : message;

        ToastMessageLabel.Text = text;
        AccentBar.Color = accent;
        IconLabel.Text = glyph;
        IconLabel.TextColor = accent;
        IconCircle.BackgroundColor = accent.WithAlpha(0.15f);

        SemanticScreenReader.Announce(text);

        Toast.CancelAnimations();
        this.AbortAnimation(HeightAnimationName);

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