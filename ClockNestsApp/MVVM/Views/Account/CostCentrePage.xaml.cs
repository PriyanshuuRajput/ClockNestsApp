using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.Services.Shared;

namespace ClockNestsApp.MVVM.Views.Account;

public partial class CostCentrePage : ContentPage
{
    private readonly CostCentreViewModel _viewModel;

    public CostCentrePage(UserContextService userContext)
    {
        InitializeComponent();
        BindingContext = _viewModel = new CostCentreViewModel(userContext);
    }

    private async void OnSetClicked(object? sender, EventArgs e)
    {
        _viewModel.Save();
        await ToastView.ShowAsync("Default cost centre set.", true);
        await Navigation.PopAsync();
    }

    private async void OnClearClicked(object? sender, EventArgs e)
    {
        _viewModel.Clear();
        await ToastView.ShowAsync("Default cost centre cleared.", true);
        await Navigation.PopAsync();
    }

    private async void OnCancelClicked(object? sender, EventArgs e) => await Navigation.PopAsync();
}