using ClockNestsApp.MVVM.Views.Account;
using ClockNestsApp.MVVM.Views.Announcements;
using ClockNestsApp.MVVM.Views.Home.Dashboard;
using ClockNestsApp.MVVM.Views.Home.IncidentUploads;

namespace ClockNestsApp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute("changepassword", typeof(PasswordChangePage));
            Routing.RegisterRoute("changeregion", typeof(RegionChangePage));
            Routing.RegisterRoute("costcentre", typeof(CostCentrePage));
            Routing.RegisterRoute("announcements", typeof(AnnouncementPage));
            Routing.RegisterRoute("incidents", typeof(IncidentUploads));
        }

        protected override bool OnBackButtonPressed()
        {
            if (Navigation.NavigationStack.Count > 1)
                return base.OnBackButtonPressed();

            if (CurrentPage is not Dashboard)
            {
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    await GoToAsync("//dashboard");
                });

                return true;
            }

            return base.OnBackButtonPressed();
        }
    }
}