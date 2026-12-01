using MVVM.Views.Account;
using Plugin.Firebase.CloudMessaging;

namespace ClockNestsApp
{
    public partial class App : Application
    {
        private readonly IServiceProvider _serviceProvider;
        public App(IServiceProvider serviceProvider)
        {
            InitializeComponent();
            _serviceProvider = serviceProvider;
            var notificationmsg = CrossFirebaseCloudMessaging.Current;
            notificationmsg.NotificationReceived += (sender, eventArgs) =>
            {
                System.Diagnostics.Debug.WriteLine("FCM received");
                var notify = eventArgs.Notification;
                System.Diagnostics.Debug.WriteLine($"Title:{notify?.Title}");
                System.Diagnostics.Debug.WriteLine($"Body;{notify?.Body}");
            };

            notificationmsg.NotificationTapped += (sender, eventArgs) =>
            {
                System.Diagnostics.Debug.WriteLine("FCM Notification tapped");
                var notify = eventArgs.Notification;
                System.Diagnostics.Debug.WriteLine($"Title:{notify?.Title}");
                System.Diagnostics.Debug.WriteLine($"Body:{notify?.Body}");
            };
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var loginPage = _serviceProvider.GetRequiredService<Login>();

            return new Window(new NavigationPage(loginPage));
        }
    }
}
