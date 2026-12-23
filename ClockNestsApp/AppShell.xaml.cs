using ClockNestsApp.MVVM.Views.Home.Dashboard;

namespace ClockNestsApp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
        }

        protected override bool OnBackButtonPressed()
        {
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