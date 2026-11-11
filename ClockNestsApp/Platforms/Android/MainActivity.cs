using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using ClockNestsApp.Services.Shared;

namespace ClockNestsApp
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    [IntentFilter(
        new[] { Android.Content.Intent.ActionView },
        Categories = new[]
        {
            Android.Content.Intent.CategoryDefault,
            Android.Content.Intent.CategoryBrowsable
        },
        DataScheme = "https",
        DataHost = "hatchdesk-001-site1.ftempurl.com",
        DataPathPrefix = "/reset-password",
        AutoVerify = true)
    ]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            ForwardResetLink(Intent?.Data);
        }

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent); 
            SetIntent(intent, null);
            ForwardResetLink(intent?.Data);
        }

        private void ForwardResetLink(Android.Net.Uri? androidUri)
        {
            if (androidUri == null)
                return;
            var uri = new System.Uri(androidUri.ToString());
            var service = IPlatformApplication.Current?.Services.GetService<DeepLinkService>();
            service?.HandleLink(uri);
        }
    }
}
