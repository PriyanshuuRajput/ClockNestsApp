namespace ClockNestsApp.Controls;

public partial class LeaveRequestSheet : ContentView
{
    public static readonly BindableProperty ShowDatesProperty =
        BindableProperty.Create(nameof(ShowDates), typeof(bool), typeof(LeaveRequestSheet), true);

    public bool ShowDates
    {
        get => (bool)GetValue(ShowDatesProperty);
        set => SetValue(ShowDatesProperty, value);
    }

    public LeaveRequestSheet() => InitializeComponent();
}