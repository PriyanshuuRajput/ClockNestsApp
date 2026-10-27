namespace ClockNestsApp.MVVM.Views.Home.Dashboard;

public partial class Dashboard : ContentPage
{
	public Dashboard()
	{
		InitializeComponent();
	}

    private async void ClockIn_Clicked(object sender, EventArgs e)
    {
        await DisplayAlertAsync("Clock In","Your clock-in API will be connected here.","OK");
    }

}