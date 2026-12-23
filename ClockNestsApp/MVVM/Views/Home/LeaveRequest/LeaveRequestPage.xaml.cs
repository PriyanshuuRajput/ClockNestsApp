using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models.AbsenteeRecordModels;
using ClockNestsApp.MVVM.ViewModels.LeaveRequestViewModels;

namespace ClockNestsApp.MVVM.Views.Home.LeaveRequest;

public partial class LeaveRequestPage : ContentPage
{
    private readonly LeaveRequestViewModel viewModel;
    private bool hasLoaded;

    public LeaveRequestPage(LeaveRequestViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = this.viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (hasLoaded) return;
        hasLoaded = true;
        await viewModel.LoadAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        if (ConfirmationView.TryDismiss()) return true;
        if (viewModel.IsSheetOpen) { viewModel.CloseSheets(); return true; }
        return base.OnBackButtonPressed();
    }

    private void OnStatusLabelChanged(object? sender, EventArgs e)
    {
        if (sender is not Label label || label.BindingContext is not AbsenteeRecord request) return;

        var status = request.StatusDisplay?.ToString()?.ToLowerInvariant() ?? "";
        bool Has(string word) => status.Contains(word);

        var hex =
            Has("declin") || Has("reject") || Has("unauthori") ? "#C23B3A" :
            Has("authori") || Has("approv") ? "#159568" :
            Has("request") || Has("pending") ? "#B87400" :
            "#66788A";

        label.TextColor = Color.FromArgb(hex);
    }

    private void OnRequestTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is AbsenteeRecord request)
            viewModel.SelectRequest(request);
    }

    private void OnScrimTapped(object? sender, TappedEventArgs e) => viewModel.CloseSheets();
}