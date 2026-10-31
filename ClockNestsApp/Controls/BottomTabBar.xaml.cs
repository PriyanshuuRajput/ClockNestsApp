using Microsoft.Maui.Controls.Shapes;

namespace ClockNestsApp.Controls;

public partial class BottomTabBar : ContentView
{
    static readonly Color Active = Color.FromArgb("#168FAE");
    static readonly Color Inactive = Color.FromArgb("#78899A");

    public static readonly BindableProperty LeaveBadgeCountProperty =
        BindableProperty.Create(nameof(LeaveBadgeCount), typeof(int), typeof(BottomTabBar), 2,
            propertyChanged: (b, _, __) => ((BottomTabBar)b).Refresh());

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
        var tabs = new (string Route, Image Icon, string IconName, Label Text, Ellipse Dot)[]
        {
            ("dashboard",  HomeIcon,       "homeicon",     HomeLabel,       HomeDot),
            ("attendance", AttendanceIcon, "clockicon",    AttendanceLabel, AttendanceDot),
            ("leave",      LeaveIcon,      "calendaricon", LeaveLabel,      LeaveDot),
            ("payroll",    PayrollIcon,    "payrollicon",  PayrollLabel,    PayrollDot),
        };

        foreach (var t in tabs)
        {
            bool on = t.Route == _selected;

            t.Icon.Source = on ? $"{t.IconName}_active.png" : $"{t.IconName}.png";
            t.Text.TextColor = on ? Active : Inactive;
            t.Text.FontAttributes = on ? FontAttributes.Bold : FontAttributes.None;
            t.Dot.Opacity = on ? 1 : 0;
        }

        //LeaveBadge.IsVisible = LeaveBadgeCount > 0;
        //LeaveBadgeLabel.Text = LeaveBadgeCount.ToString();
    }

    async void OnTabTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not View v || string.IsNullOrEmpty(v.ClassId)) return;
        await Shell.Current.GoToAsync($"//{v.ClassId}");
    }

    async void OnFabTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            var page = Application.Current?.Windows.FirstOrDefault()?.Page;

            if (page == null)
                return;

            await page.Navigation.PushModalAsync(new ClockIn(), false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}