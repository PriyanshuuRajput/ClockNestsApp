using IconFont.Maui.FontAwesome;
using Microsoft.Maui.Controls.Shapes;

namespace ClockNestsApp.Controls;

public partial class BottomTabBar : ContentView
{
    static readonly Color Active = Color.FromArgb("#168FAE");
    static readonly Color Inactive = Color.FromArgb("#78899A");

    CancellationTokenSource? _pulseCts;
    bool _busy;

    static readonly Color Teal = Color.FromArgb("#168FAE");
    static readonly Color Green = Color.FromArgb("#2EAD6B");
    static readonly Color Red = Color.FromArgb("#D64545");
    static readonly Color Orange = Color.FromArgb("#E49A24");
    bool _isClockedIn;
    Color IdleColor => _isClockedIn ? Orange : Teal;

    public static readonly BindableProperty LeaveBadgeCountProperty =
        BindableProperty.Create(nameof(LeaveBadgeCount), typeof(int), typeof(BottomTabBar), 2,
            propertyChanged: (b, _, __) => ((BottomTabBar)b).Refresh());
    public void SetClockedIn(bool isClockedIn)
    {
        _isClockedIn = isClockedIn;
        ClockInfo.Text = isClockedIn ? "Clock out" : "Clock in";
        ClockInfo.TextColor = IdleColor;
        FabRing.Fill = new SolidColorBrush(IdleColor);

        if (!_busy)
            Fab.BackgroundColor = IdleColor;
    }
    public int LeaveBadgeCount
    {
        get => (int)GetValue(LeaveBadgeCountProperty);
        set => SetValue(LeaveBadgeCountProperty, value);
    }

    public event EventHandler? ClockInTapped;

    string _selected = "dashboard";

    public BottomTabBar()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            var loc = Shell.Current?.CurrentState?.Location?.ToString() ?? "";
            _selected = loc.Trim('/').Split('/').Last();
            Refresh();
        };
    }

    void Refresh()
    {
        var current = _selected is "payroll" ? "more" : _selected;

        var pngTabs = new (string Route, Image Icon, string IconName, Label Text, Ellipse Dot)[]
        {
        ("dashboard",  HomeIcon,       "homeicon",     HomeLabel,       HomeDot),
        ("attendance", AttendanceIcon, "clockicon",    AttendanceLabel, AttendanceDot),
        ("leave",      LeaveIcon,      "calendaricon", LeaveLabel,      LeaveDot),
        };

        foreach (var t in pngTabs)
        {
            bool on = t.Route == current;
            t.Icon.Source = on ? $"{t.IconName}_active.png" : $"{t.IconName}.png";
            t.Text.TextColor = on ? Active : Inactive;
            t.Text.FontAttributes = on ? FontAttributes.Bold : FontAttributes.None;
            t.Dot.Opacity = on ? 1 : 0;
        }

        var glyphTabs = new (string Route, Image Icon, string Glyph, Label Text, Ellipse Dot)[]
        {
        ("incidents", IncidentsIcon, FontAwesomeSolid.TriangleExclamation, IncidentsLabel, IncidentsDot),
        ("more",      MoreIcon,      FontAwesomeSolid.Ellipsis,             MoreLabel,      MoreDot),
        };

        foreach (var t in glyphTabs)
        {
            bool on = t.Route == current;
            t.Icon.Source = Glyph(t.Glyph, on);
            t.Text.TextColor = on ? Active : Inactive;
            t.Text.FontAttributes = on ? FontAttributes.Bold : FontAttributes.None;
            t.Dot.Opacity = on ? 1 : 0;
        }
    }
    static ImageSource Glyph(string glyph, bool active) => new FontImageSource
    {
        FontFamily = FontAwesome.FontFamily,
        Glyph = glyph,
        Color = active ? Active : Inactive,
        Size = 22
    };

    async void OnTabTapped(object? sender, TappedEventArgs e)
    {
        var route = (sender as View)?.ClassId;
        var shell = Shell.Current;

        if (string.IsNullOrEmpty(route) || shell is null)
            return;

        try
        {
            await shell.GoToAsync($"//{route}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("NAV ERROR: " + ex);
        }
    }

    async void OnFabTapped(object? sender, TappedEventArgs e)
    {
        if (_busy) return;
        ClockInTapped?.Invoke(this, EventArgs.Empty);
    }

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

        Fab.BackgroundColor = IdleColor;
        FabIcon.Source = "fingerprinticon.png";
        _busy = false;
    }
}