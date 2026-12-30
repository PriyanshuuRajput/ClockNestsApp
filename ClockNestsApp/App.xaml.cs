using MVVM.Views.Account;
using Plugin.Firebase.CloudMessaging;
using ClockNestsApp.Common;

namespace ClockNestsApp
{
    public partial class App : Application
    {
        private readonly IServiceProvider _serviceProvider;
        public App(IServiceProvider serviceProvider)
        {
            InitializeComponent();
            _serviceProvider = serviceProvider;

            var messaging = CrossFirebaseCloudMessaging.Current;

            messaging.NotificationReceived += (sender, e) =>
            {
                if (DeviceInfo.Platform == DevicePlatform.iOS)
                    ShowMessage(e.Notification?.Title, e.Notification?.Body);
            };
            messaging.NotificationTapped += (sender, e) =>
                ShowMessage(e.Notification?.Title, e.Notification?.Body);
        }

        private void ShowMessage(string? title, string? body)
        {
            var localBody = ConvertNotificationTime(body);
            var lines = (localBody ?? string.Empty).Split('\n', 2);
            var message = lines[0];
            var dateText = lines.Length > 1 ? lines[1] : null;

            MainThread.BeginInvokeOnMainThread(async () =>
            {
                for (int i = 0; i < 20 && !Controls.ToastView.IsReady; i++)
                    await Task.Delay(250);

                await Controls.ToastView.ShowNotificationAsync(
                    title ?? "ClockNests", message, dateText);
            });
        }

        private string? ConvertNotificationTime(string? body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return body;

            var lines = body.Split('\n');

            if (lines.Length < 2)
                return body;

            lines[1] = Helper.ConvertUtcToLocalTime(lines[1].Trim());

            return string.Join("\n", lines);
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var loginPage = _serviceProvider.GetRequiredService<Login>();

            return new Window(new NavigationPage(loginPage));
        }
    }
}