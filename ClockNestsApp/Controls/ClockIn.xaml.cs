using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;

namespace ClockNestsApp.Controls;

public partial class ClockIn : ContentPage
{
	public ClockIn()
	{
        InitializeComponent();

        this.On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.OverFullScreen);
        TimeLabel.Text = DateTime.Now.ToString("dddd, hh:mm tt");
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Sheet.TranslationY = 400;
        await Sheet.TranslateTo(0, 0, 250, Easing.CubicOut);
    }

    private async void ClockInClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync(false);
    }

    private async void CancelClicked(object? sender, EventArgs e) => await Navigation.PopModalAsync(false);

    private async void CloseTapped(object? sender, TappedEventArgs e) => await Navigation.PopModalAsync(false);
}
