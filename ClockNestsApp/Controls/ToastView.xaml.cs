namespace ClockNestsApp.Controls;

public partial class ToastView : ContentView
{
    private static ToastView? _current;
    private CancellationTokenSource? _cts;

    public ToastView()
    {
        InitializeComponent();
        _current = this;
    }

    public static Task ShowSuccessAsync(string message) => ShowAsync(message, true);

    public static Task ShowErrorAsync(string message) => ShowAsync(message, false);

    public static Task ShowAsync(string? message, bool success, int durationMs = 2200)
    {
        var toast = _current;
        if (toast is null)
            return Task.CompletedTask; 

        return MainThread.InvokeOnMainThreadAsync(() => toast.ShowInternalAsync(message, success, durationMs));
    }

    private async Task ShowInternalAsync(string? message, bool success, int durationMs)
    {
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();

        ToastMessageLabel.Text = message ?? (success ? "Done" : "Something went wrong");
        Toast.BackgroundColor = Color.FromArgb(success ? "#2EAD6B" : "#D64545");

        Toast.Opacity = 0;
        Toast.TranslationY = -20;
        Toast.IsVisible = true;

        await Task.WhenAll(
            Toast.FadeToAsync(1, 200),
            Toast.TranslateToAsync(0, 0, 200, Easing.CubicOut));

        try
        {
            await Task.Delay(durationMs, cts.Token);
        }
        catch (TaskCanceledException)
        {
            return; 
        }

        await Toast.FadeToAsync(0, 200);
        Toast.IsVisible = false;
    }
    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        _cts?.Cancel();                    // auto-hide timer band
        await Toast.FadeToAsync(0, 150);
        Toast.IsVisible = false;
    }
}