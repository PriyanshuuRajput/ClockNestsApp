using IconFont.Maui.FontAwesome;

namespace ClockNestsApp.Controls;

public enum PopupTone { Danger, Warning, Info, Success }

public class PopupOptions
{
    public PopupTone Tone { get; set; } = PopupTone.Info;
    public string Icon { get; set; } = FontAwesomeSolid.CircleInfo;
    public Color? IconBackground { get; set; }
    public Color? IconColor { get; set; }
    public string Title { get; set; } = "";
    public string? Message { get; set; }
    public string PrimaryText { get; set; } = "OK";
    public string? PrimaryIcon { get; set; } = FontAwesomeSolid.Check;
    public Func<Task>? OnPrimary { get; set; }
    public string? SecondaryText { get; set; } = "Cancel";
    public Func<Task>? OnSecondary { get; set; }
    public bool Dismissible { get; set; } = true;
}

public partial class ConfirmationView : ContentView
{
    static ConfirmationView? _current;

    readonly PopupOptions _o;
    readonly TaskCompletionSource<bool> _tcs = new();
    bool _busy, _closing;

    ConfirmationView(PopupOptions options)
    {
        InitializeComponent();
        _o = options;
        Sheet.TranslationY = 1200;
        Apply();
    }

    public static async Task<bool> ShowAsync(PopupOptions options)
    {
        if (_current is not null) return false;

        var page = Shell.Current?.CurrentPage
                   ?? Application.Current?.Windows.FirstOrDefault()?.Page;
        if (page is not ContentPage contentPage) return false;

        var scroll = ((IVisualTreeElement)contentPage).GetVisualTreeDescendants()
                         .OfType<ScrollView>().FirstOrDefault();
        var savedY = scroll?.ScrollY ?? 0;

        Grid host;
        if (contentPage.Content is Grid g) host = g;
        else
        {
            var old = contentPage.Content;
            host = new Grid();
            contentPage.Content = null;
            if (old is not null) host.Children.Add(old);
            contentPage.Content = host;
        }

        var view = new ConfirmationView(options);
        Grid.SetRowSpan(view, Math.Max(1, host.RowDefinitions.Count));
        Grid.SetColumnSpan(view, Math.Max(1, host.ColumnDefinitions.Count));

        host.Children.Add(view);
        _current = view;

        try
        {
            if (scroll != null) _ = RestoreScrollAsync(scroll, savedY);
            await view.OpenAsync();
            var result = await view._tcs.Task;
            if (scroll != null) _ = RestoreScrollAsync(scroll, savedY);
            return result;
        }
        finally { _current = null; }
    }

    static async Task RestoreScrollAsync(ScrollView s, double y)
    {
        foreach (var delay in new[] { 0, 60, 160 })
        {
            await Task.Delay(delay);
            if (Math.Abs(s.ScrollY - y) > 1)
                await s.ScrollToAsync(0, y, false);
        }
    }

    public static bool TryDismiss()
    {
        if (_current is null) return false;
        _ = _current.DismissAsync();
        return true;
    }


    record Palette(Color Tint, Color Icon, Color Main, Color OnMain);
    static Color C(string hex) => Color.FromArgb(hex);

    static Palette Tone(PopupTone t, bool dark) => (t, dark) switch
    {
        (PopupTone.Danger, false) => new(C("#FCEBEB"), C("#C23B3A"), C("#C23B3A"), Colors.White),
        (PopupTone.Danger, true) => new(C("#3A1F22"), C("#F08A89"), C("#D14B4A"), Colors.White),
        (PopupTone.Warning, false) => new(C("#FFF0D9"), C("#C9820F"), C("#E49A24"), C("#3A2400")),
        (PopupTone.Warning, true) => new(C("#3F2E12"), C("#F5B94D"), C("#E49A24"), C("#3A2400")),
        (PopupTone.Success, false) => new(C("#DDF3EA"), C("#159568"), C("#159568"), Colors.White),
        (PopupTone.Success, true) => new(C("#173A2C"), C("#5BD9A4"), C("#159568"), Colors.White),
        (_, false) => new(C("#DDF7FC"), C("#168FAE"), C("#168FAE"), Colors.White),
        _ => new(C("#12384A"), C("#6CD3EC"), C("#168FAE"), Colors.White),
    };

    void Apply()
    {
        bool dark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var p = Tone(_o.Tone, dark);

        Sheet.BackgroundColor = dark ? C("#182A38") : Colors.White;
        Handle.Color = dark ? C("#3A4E5F") : C("#D5DEE7");
        Scrim.BackgroundColor = dark ? C("#40000000") : C("#26123B58");
        TitleLabel.TextColor = dark ? C("#E6F0F7") : C("#123B58");
        MessageLabel.TextColor = dark ? C("#8FA3B4") : C("#78899A");

        IconTile.BackgroundColor = _o.IconBackground ?? p.Tint;
        IconLabel.Text = _o.Icon;
        IconLabel.TextColor = _o.IconColor ?? p.Icon;

        TitleLabel.Text = _o.Title;
        MessageLabel.Text = _o.Message;
        MessageLabel.IsVisible = !string.IsNullOrWhiteSpace(_o.Message);

        PrimaryBtn.BackgroundColor = p.Main;
        PrimaryLabel.Text = _o.PrimaryText;
        PrimaryLabel.TextColor = p.OnMain;
        PrimaryIconLabel.Text = _o.PrimaryIcon;
        PrimaryIconLabel.TextColor = p.OnMain;
        PrimaryIconLabel.IsVisible = !string.IsNullOrEmpty(_o.PrimaryIcon);
        Spinner.Color = p.OnMain;

        bool hasSecondary = !string.IsNullOrWhiteSpace(_o.SecondaryText);
        SecondaryBtn.IsVisible = hasSecondary;
        SecondaryBtn.BackgroundColor = dark ? C("#223646") : C("#EEF2F6");
        SecondaryLabel.Text = _o.SecondaryText;
        SecondaryLabel.TextColor = dark ? C("#E6F0F7") : C("#123B58");

        if (!hasSecondary)
        {
            Grid.SetColumn(PrimaryBtn, 0);
            Grid.SetColumnSpan(PrimaryBtn, 2);
        }
    }

    Task OpenAsync() => Task.WhenAll(
        Scrim.FadeTo(1, 180),
        Sheet.TranslateTo(0, 0, 280, Easing.CubicOut));

    async Task CloseAsync(bool result)
    {
        if (_closing) return;
        _closing = true;

        await Task.WhenAll(
            Scrim.FadeTo(0, 160),
            Sheet.TranslateTo(0, Math.Max(Sheet.Height, 200) + 40, 200, Easing.CubicIn));

        if (Parent is Layout layout) layout.Remove(this);
        _tcs.TrySetResult(result);
    }

    Task DismissAsync() => _o.Dismissible && !_busy ? CloseAsync(false) : Task.CompletedTask;

    void SetBusy(bool busy)
    {
        _busy = busy;
        PrimaryContent.IsVisible = !busy;
        Spinner.IsVisible = busy;
        Spinner.IsRunning = busy;
        SecondaryBtn.Opacity = busy ? 0.5 : 1;
    }

    async void OnPrimaryTapped(object? sender, TappedEventArgs e)
    {
        if (_busy || _closing) return;

        if (_o.OnPrimary is null) { await CloseAsync(true); return; }

        SetBusy(true);
        try
        {
            await _o.OnPrimary();
            await CloseAsync(true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            SetBusy(false);
        }
    }

    async void OnSecondaryTapped(object? sender, TappedEventArgs e)
    {
        if (_busy || _closing) return;

        if (_o.OnSecondary is not null)
        {
            try { await _o.OnSecondary(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        }
        await CloseAsync(false);
    }

    async void OnScrimTapped(object? sender, TappedEventArgs e) => await DismissAsync();

    void OnPan(object? sender, PanUpdatedEventArgs e)
    {
        if (!_o.Dismissible || _busy || _closing) return;

        switch (e.StatusType)
        {
            case GestureStatus.Running:
                Sheet.TranslationY = Math.Max(0, e.TotalY);
                break;
            case GestureStatus.Completed:
            case GestureStatus.Canceled:
                if (Sheet.TranslationY > 90) _ = CloseAsync(false);
                else _ = Sheet.TranslateTo(0, 0, 160, Easing.CubicOut);
                break;
        }
    }
}