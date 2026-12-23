using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models.WeeklySummaryModels;
using ClockNestsApp.MVVM.ViewModels.TimeRegisterViewModels;
using ClockNestsApp.Services.Shared;
using ClockNestsApp.Services.TimeRegister;

namespace ClockNestsApp.MVVM.Views.Home.TimeRegister;

public partial class TimeRegisterPage : ContentPage
{
    private readonly TimeRegisterViewModels viewModel;

    public TimeRegisterPage(TimeRegisterViewModels viewModel)
    {
        InitializeComponent();
        BindingContext = this.viewModel = viewModel;
    }

    private bool hasLoaded;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (hasLoaded) return;
        hasLoaded = true;
        await viewModel.LoadWeekAsync();
    }

    private void OnDayTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is WeeklySummary day)
            viewModel.SelectDay(day);
    }

    private void OnScrimTapped(object? sender, TappedEventArgs e) => viewModel.CloseSheets();

    private WeeklySummary? DayFrom(object? sender) =>
        (sender as BindableObject)?.BindingContext as WeeklySummary;

    private async void OnViewRecordTapped(object? sender, TappedEventArgs e)
    {
        var day = DayFrom(sender);
        if (day == null)
        {
            await ToastView.ShowAsync("Please select a day to view the work record.", ToastType.Warning);
            return;
        }

        var services = App.Current!.Handler!.MauiContext!.Services;
        var page = new TimeRegisterRecordPage(
            services.GetRequiredService<TimeRegisterRecordViewModel>(),
            services.GetRequiredService<TimeRegisterService>(),
            services.GetRequiredService<UserContextService>(),
            day);

        await Navigation.PushAsync(page);
    }

    private void OnBookHolidayTapped(object? sender, TappedEventArgs e)
    {
        if (DayFrom(sender) is WeeklySummary day)
            viewModel.OpenHolidaySheet(day);
    }

    private async void OnWeekDateSelected(object? sender, DateChangedEventArgs e)
    {
        if (e.NewDate is not DateTime picked) return;
        await viewModel.GoToDateAsync(picked);
        WeekPicker.Date = null;
    }
    private void OnAvailabilityRowTapped(object? sender, TappedEventArgs e)
    {
        if (DayFrom(sender) is WeeklySummary day)
            day.IsAvailableForShift = !day.IsAvailableForShift;
    }
    protected override bool OnBackButtonPressed()
    {
        if (viewModel.IsSheetOpen) { viewModel.CloseSheets(); return true; }
        if (viewModel.IsEditing) { viewModel.CancelCommand.Execute(null); return true; }
        return base.OnBackButtonPressed();
    }
}