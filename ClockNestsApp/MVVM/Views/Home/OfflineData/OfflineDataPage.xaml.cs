using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.ViewModels.OfflineDataViewModels;
using ClockNestsApp.Services.Shared;

namespace ClockNestsApp.MVVM.Views.Home.OfflineData;

public partial class OfflineDataPage : ContentPage
{
    private readonly OfflineDataViewModel _viewModel;
    private readonly UserContextService _userContext;

    public OfflineDataPage(OfflineDataViewModel viewModel, UserContextService userContext)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        _userContext = userContext;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        BottomBar.SetClockedIn(_userContext.loggedInUser?.IsClockedIn == true);

        try { await _viewModel.LoadAsync(); }
        catch (Exception ex) { _ = ToastView.ShowErrorAsync(ex.Message); }
    }

    private async void OnSyncClicked(object? sender, EventArgs e)
    {
        if (!_viewModel.CanSync) return;

        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            _ = ToastView.ShowWarningAsync("No internet. Your punches are still saved on this phone.");
            return;
        }

        try
        {
            int left = await _viewModel.SyncAsync();
            if (left > 0)
            {
                _ = ToastView.ShowWarningAsync($"{left} not sent. Try again.");
                return;
            }

            await Task.Delay(3000);
            _viewModel.HideSuccess();
        }
        catch (Exception ex) { _ = ToastView.ShowErrorAsync(ex.Message); }
    }

}