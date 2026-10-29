
namespace ClockNestsApp.MVVM.Views.Home.Dashboard;

public partial class Dashboard : ContentPage
{
    public Dashboard()
    {
        InitializeComponent();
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
