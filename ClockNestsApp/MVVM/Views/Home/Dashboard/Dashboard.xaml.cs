
using ClockNestsApp.MVVM.Models;

namespace ClockNestsApp.MVVM.Views.Home.Dashboard;

public partial class Dashboard : ContentPage
{
    private readonly MobileAppLoginDetails _details;

    public Dashboard(MobileAppLoginDetails details, User? user)
    {
        InitializeComponent();

        _details = details;
        EmployeeName.Text = $"Welcome back, {_details.EmployeeName ?? "Employee"}";
        var employee = details.OtherEmployees?.FirstOrDefault(e => e.Id == user.EmployeeId);

        if (employee?.EmployeePhoto?.Photo is { Length: > 0 } photoBytes)
        {
            Photo.Source = ImageSource.FromStream(
                () => new MemoryStream(photoBytes));
        }
    }

    private static async Task LoadDashboardAsync()
    {
        await Task.Delay(1000);
    }

    private async void OnDashboardRefresh(object sender, EventArgs e)
    {
        try
        {
            await LoadDashboardAsync();
        }
        catch (Exception)
        {
            await DisplayAlertAsync("Refresh Failed","Unable to refresh dashboard.","OK");
        }
        finally
        {
            DashboardRefreshView.IsRefreshing = false;
        }
    }

    private async void ClockIn_Clicked(object sender, EventArgs e)
    {
        await DisplayAlertAsync("Clock In","Your clock-in API will be connected here.","OK");
    }
}
