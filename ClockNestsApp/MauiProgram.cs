using ClockNestsApp.MVVM.Models.IncidentUploadModels;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.MVVM.ViewModels.IncidentUploadViewModels;
using ClockNestsApp.MVVM.ViewModels.LeaveRequestViewModels;
using ClockNestsApp.MVVM.ViewModels.TimeRegisterViewModels;
using ClockNestsApp.MVVM.Views.Account;
using ClockNestsApp.MVVM.Views.Home.LeaveRequest;
using ClockNestsApp.MVVM.Views.Home.TimeRegister;
using ClockNestsApp.Services.Account;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.IncidentsUpload;
using ClockNestsApp.Services.LeaveRequest;
using ClockNestsApp.Services.Shared;
using ClockNestsApp.Services.TimeRegister;
using CommunityToolkit.Maui;
using IconFont.Maui.FontAwesome;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using MVVM.Views.Account;
using Plugin.Maui.Biometric;

#if ANDROID || IOS
using Plugin.Firebase.Bundled.Shared;
using Plugin.Firebase.CloudMessaging;

#endif

#if ANDROID
using Microsoft.Maui.ApplicationModel;
using Plugin.Firebase.Bundled.Platforms.Android;
using ClockNestsApp.Services.Announcements;
using ClockNestsApp.MVVM.ViewModels;
using ClockNestsApp.MVVM.Views.Announcements;
#elif IOS
using Plugin.Firebase.Bundled.Platforms.iOS;
#endif

namespace ClockNestsApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkitCamera()   
                .UseFontAwesome()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                })
                .RegisterFirebaseServices();

            builder.Services.AddTransient<AuthTokenHandler>();
            builder.Services.AddHttpClient("ClockNestClient", client =>
            {
                // Production API
               client.BaseAddress = new Uri("https://hatchdesk-001-site1.ftempurl.com/api/");

                // Mobile Local  API
              //  client.BaseAddress = new Uri("http://192.168.1.3:5160/");

                // Local API
                // client.BaseAddress = new Uri("https://localhost:7137/");

            }).AddHttpMessageHandler<AuthTokenHandler>();

            // Biometric
            builder.Services.AddSingleton<IBiometric>(BiometricAuthenticationService.Default);

            // Services
            builder.Services.AddTransient<AuthService>();
            builder.Services.AddTransient<DashboardService>();
            builder.Services.AddTransient<IncidentsUploadService>();
            builder.Services.AddTransient<TimeRegisterService>();
            builder.Services.AddTransient<LeaveRequestService>();
            builder.Services.AddTransient<ClockNestsApp.Services.Announcements.AnnouncementService>();
            builder.Services.AddTransient<ClockNestsApp.Services.Account.Security>();
            builder.Services.AddSingleton<UserContextService>();
            //builder.Services.AddSingleton<DeepLinkService>();
            //builder.Services.AddSingleton<ResetLinkHandler>();

            // Login
            builder.Services.AddTransient<LoginViewModels>();
            builder.Services.AddTransient<Login>();
            // Incident Uploads
            builder.Services.AddTransient<IncidentUploadViewModel>();
            builder.Services.AddTransient<IncidentUploads>();
            // Forgot Password
            builder.Services.AddTransient<ForgotPasswordViewModel>();
            builder.Services.AddTransient<Forgot>();
            // Face Register
            builder.Services.AddTransient<ClockNestsApp.MVVM.ViewModels.FaceRegisterViewModels.FaceRegisterViewModel>();
            builder.Services.AddTransient<ClockNestsApp.MVVM.Views.Home.FaceRegister.FaceRegisterPage>();
            // Time Register
            builder.Services.AddTransient<TimeRegisterViewModels>();
            builder.Services.AddTransient<TimeRegisterPage>();
            builder.Services.AddTransient<TimeRegisterRecordViewModel>();
            builder.Services.AddTransient<TimeRegisterRecordPage>();

            //Leave Request
            builder.Services.AddTransient<LeaveRequestViewModel>();
            builder.Services.AddTransient<LeaveRequestPage>();

            //Announcement
            builder.Services.AddTransient<ClockNestsApp.MVVM.ViewModels.AnnouncementViewModel>();
            builder.Services.AddTransient<ClockNestsApp.MVVM.Views.Announcements.AnnouncementPage>();

            builder.Services.AddSingleton<ClockNestsApp.Services.FaceRecognition.FaceService>();

            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("BorderlessEntry", (handler, view) =>
                {
                if (view is not Entry { StyleId: "BorderlessEntry" })
                        return;

#if ANDROID
                    handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
                    handler.PlatformView.Background = null;
                    handler.PlatformView.SetPadding(0, 0, 0, 0);
#elif IOS || MACCATALYST
                    handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                    handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#elif WINDOWS
                    var tb = handler.PlatformView;
                    tb.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
                    tb.Resources["TextControlBorderThemeThickness"] = new Microsoft.UI.Xaml.Thickness(0);
                    tb.Resources["TextControlBorderThemeThicknessFocused"] = new Microsoft.UI.Xaml.Thickness(0);
#endif
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }

        // Firebase initialization
        private static MauiAppBuilder RegisterFirebaseServices(this MauiAppBuilder builder)
        {
#if ANDROID || IOS

            var firebaseSettings = new CrossFirebaseSettings(isCloudMessagingEnabled: true);

            builder.ConfigureLifecycleEvents(events =>
            {
#if ANDROID
                events.AddAndroid(android =>
                    android.OnCreate((activity, _) =>
                    {
                        CrossFirebase.Initialize(activity,() => Platform.CurrentActivity,firebaseSettings);
                    }));

#elif IOS
                events.AddiOS(ios =>
                    ios.WillFinishLaunching((_, __) =>
                    {
                        CrossFirebase.Initialize(firebaseSettings);
                        return false;
                    }));
#endif
            });

            // Register Firebase Cloud Messaging
            builder.Services.AddSingleton(_ => CrossFirebaseCloudMessaging.Current);

#endif

            return builder;
        }
    }
}
