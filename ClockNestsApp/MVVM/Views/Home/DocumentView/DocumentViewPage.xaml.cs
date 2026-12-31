using Android.Widget;
using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.ViewModels.DocumentViewerViewModels;

namespace ClockNestsApp.MVVM.Views.Home.DocumentView;

public partial class DocumentViewPage : ContentPage
{
    private readonly DocumentViewerViewModel _viewModel;
    private double _zoom = 1;

    public DocumentViewPage(byte[] documentBytes)
    {
        InitializeComponent();
        BindingContext = _viewModel = new DocumentViewerViewModel(documentBytes);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RunAsync(_viewModel.LoadAsync);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.DeleteTempFile();
    }

    private static async Task RunAsync(Func<Task> action)
    {
        try { await action(); }
        catch (Exception ex) { _ = ToastView.ShowErrorAsync(ex.Message); }
    }

    private async void OnPreviousClicked(object? sender, EventArgs e) => await GoToAsync(_viewModel.PageIndex - 1);
    private async void OnNextClicked(object? sender, EventArgs e) => await GoToAsync(_viewModel.PageIndex + 1);

    private async Task GoToAsync(int index)
    {
        await RunAsync(() => _viewModel.ShowPageAsync(index));
        await Scroller.ScrollToAsync(0, 0, false);
    }

    private async void OnGoToClicked(object? sender, EventArgs e)
    {
        var text = await DisplayPromptAsync("Go to page", $"1 to {_viewModel.PageCount}", keyboard: Keyboard.Numeric);
        if (int.TryParse(text, out var number)) await GoToAsync(number - 1);
    }

    private void OnZoomInClicked(object? sender, EventArgs e) => SetZoom(_zoom + 0.5);
    private void OnZoomOutClicked(object? sender, EventArgs e) => SetZoom(_zoom - 0.5);
    private void OnScrollerSizeChanged(object? sender, EventArgs e) => SetZoom(_zoom);

    private void SetZoom(double zoom)
    {
        _zoom = Math.Clamp(zoom, 1, 3);
        if (Scroller.Width > 24) Viewer.WidthRequest = (Scroller.Width - 24) * _zoom;   // 1 = fit to width
    }

    private async void OnBackClicked(object? sender, EventArgs e) => await Navigation.PopAsync();
}