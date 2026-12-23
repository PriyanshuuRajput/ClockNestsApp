using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models.ClockingModels;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.Models.WeeklySummaryModels;
using ClockNestsApp.MVVM.ViewModels.TimeRegisterViewModels;
using ClockNestsApp.Services.Shared;
using ClockNestsApp.Services.TimeRegister;

namespace ClockNestsApp.MVVM.Views.Home.TimeRegister;

public partial class TimeRegisterRecordPage : ContentPage
{
    private readonly TimeRegisterRecordViewModel ViewModel;
    private readonly TimeRegisterService _timeRegisterService;
    private readonly UserContextService _userContextService;
    private readonly MobileAppLoginDetails _details;
    private readonly WeeklySummary _weeklySummary;
    public TimeRegisterRecordPage( TimeRegisterRecordViewModel viewModel, TimeRegisterService timeRegisterService, UserContextService userContextService, WeeklySummary weeklySummary)
    {
        InitializeComponent();

        ViewModel = viewModel;
        _timeRegisterService = timeRegisterService;
        _userContextService = userContextService;

        _details = userContextService.loggedInUser
            ?? throw new InvalidOperationException("Time Register opened without a signed-in session.");

        BindingContext = ViewModel;

        _weeklySummary = weeklySummary;
        _ = LoadDetails();
    }

    private async Task LoadDetails(bool isRefresh = false)
    {
        var weeklySummary = _weeklySummary;

        DateLabel.Text = weeklySummary.ShiftDate?.ToString("dddd, d MMMM") ?? "";
        EmptyRecordsLabel.IsVisible = false;

        if (!isRefresh)
        {
            ViewModel.IsLoading = true;
            ViewModel.IsLoadingSuccessful = false;
        }
        try
        {
            if (weeklySummary.EmployeeShiftId != null)
            {
                var request = new MobileAppAction
                {
                    ClockingInfo = new ClockingInfo(),
                    EmployeeShiftId = weeklySummary.EmployeeShiftId.Value,
                    UserId = _details.UserId,
                    CompanyId = _details.CompanyId,
                    MobileAppAccess = _details.MobileAppAccess
                };

                var response = await _timeRegisterService.GetWorkRecordsWithoutOvertimeAsync(request);

                ViewModel.WorkRecords = response?.WorkRecords;
            }

            EmptyRecordsLabel.IsVisible = !HasItems(ViewModel.WorkRecords);

            var notes = weeklySummary.WorkRecordNotes;

            TimesheetWorkrecordNotes.Text =
                notes != null && notes.Count > 0
                    ? notes[0].Notes
                    : "No notes available.";

            ViewModel.IsLoadingSuccessful = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);

            await ToastView.ShowErrorAsync("Unable to load work records.");
        }
        finally
        {
            ViewModel.IsLoading = false;
        }
    }
    private static bool HasItems(System.Collections.IEnumerable? items)
    {
        if (items == null) return false;
        return items.GetEnumerator().MoveNext();
    }
    private async void OnRefreshing(object? sender, EventArgs e)
    {
        await LoadDetails(isRefresh: true);
        Refresher.IsRefreshing = false;
    }
    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();
}