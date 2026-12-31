using ClockNestsApp.MVVM.Models.IncidentUploadModels;
using ClockNestsApp.MVVM.ViewModels;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.MVVM.ViewModels.IncidentUploadViewModels;
using ClockNestsApp.MVVM.ViewModels.LeaveRequestViewModels;
using ClockNestsApp.MVVM.ViewModels.OfflineDataViewModels;
using ClockNestsApp.MVVM.ViewModels.TimeRegisterViewModels;
using ClockNestsApp.MVVM.Views.Account;
using ClockNestsApp.MVVM.Views.Announcements;
using ClockNestsApp.MVVM.Views.Home.LeaveRequest;
using ClockNestsApp.MVVM.Views.Home.More;
using ClockNestsApp.MVVM.Views.Home.OfflineData;
using ClockNestsApp.MVVM.Views.Home.TimeRegister;
using ClockNestsApp.Services.Account;
using ClockNestsApp.Services.Announcements;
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
using ClockNestsApp.MVVM.Views.Home.WorkFlow;
using ClockNestsApp.MVVM.ViewModels.WorkflowViewModels;
using ClockNestsApp.MVVM.Views.Home.DocumentView;
using ClockNestsApp.MVVM.ViewModels.DocumentViewerViewModels;
using ClockNestsApp.Services.Workflow;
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

            // ==================== API Client ====================
            builder.Services.AddTransient<AuthTokenHandler>();
            builder.Services.AddHttpClient("ClockNestClient", client =>
            {
                const string indiaApi = "https://hatchdesk-001-site1.ftempurl.com/api/";
                const string ukApi = indiaApi; // TODO: your UK API address
                const string usApi = indiaApi; // TODO: your US API address

                var region = (ClockNestsApp.MVVM.Models.Enums.RegionType)
                    Preferences.Default.Get("clocknestregion",
                        (int)ClockNestsApp.MVVM.Models.Enums.RegionType.India);

                client.BaseAddress = new Uri(region switch
                {
                    ClockNestsApp.MVVM.Models.Enums.RegionType.UnitedKingdom => ukApi,
                    ClockNestsApp.MVVM.Models.Enums.RegionType.UnitedStatesOfAmerica => usApi,
                    _ => indiaApi
                });

                // Mobile Local API
                // client.BaseAddress = new Uri("http://192.168.1.3:5160/");

                // Local API
                // client.BaseAddress = new Uri("https://localhost:7137/");
            }).AddHttpMessageHandler<AuthTokenHandler>();

            // ==================== Shared (used across the app) ====================
            builder.Services.AddSingleton<UserContextService>();
            //builder.Services.AddSingleton<DeepLinkService>();
            //builder.Services.AddSingleton<ResetLinkHandler>();

            // ==================== Login & Account ====================
            builder.Services.AddSingleton<IBiometric>(BiometricAuthenticationService.Default);
            builder.Services.AddTransient<AuthService>();
            builder.Services.AddTransient<ClockNestsApp.Services.Account.Security>();
            // Login
            builder.Services.AddTransient<LoginViewModels>();
            builder.Services.AddTransient<Login>();
            // Forgot password
            builder.Services.AddTransient<ForgotPasswordViewModel>();
            builder.Services.AddTransient<Forgot>();
            // Password and region change
            builder.Services.AddTransient<PasswordChangePage>();
            builder.Services.AddTransient<RegionChangePage>();

            // ==================== Dashboard ====================
            builder.Services.AddTransient<DashboardService>();
            // Offline data (opened from the Dashboard)
            builder.Services.AddTransient<OfflineDataViewModel>();
            builder.Services.AddTransient<OfflineDataPage>();
            // Face recognition (used while clocking)
            builder.Services.AddSingleton<ClockNestsApp.Services.FaceRecognition.FaceService>();
            builder.Services.AddTransient<ClockNestsApp.MVVM.ViewModels.FaceRegisterViewModels.FaceRegisterViewModel>();
            builder.Services.AddTransient<ClockNestsApp.MVVM.Views.Home.FaceRegister.FaceRegisterPage>();
            // Work FLow Page (opened from Dashboard) 
            builder.Services.AddTransient<WorkflowViewModel>();
            builder.Services.AddTransient<WorkflowService>();
            builder.Services.AddTransient<WorkFlowPage>();
            //Document View Page 
            builder.Services.AddTransient<DocumentViewerViewModel>();
            builder.Services.AddTransient<DocumentViewPage>();
            // Cost centre
            builder.Services.AddTransient<CostCentrePage>();

            // ==================== Announcements ====================
            builder.Services.AddTransient<ClockNestsApp.Services.Announcements.AnnouncementService>();
            builder.Services.AddTransient<ClockNestsApp.MVVM.ViewModels.AnnouncementViewModel>();
            builder.Services.AddTransient<ClockNestsApp.MVVM.Views.Announcements.AnnouncementPage>();

            // ==================== Time Register ====================
            builder.Services.AddTransient<TimeRegisterService>();
            builder.Services.AddTransient<TimeRegisterViewModels>();
            builder.Services.AddTransient<TimeRegisterPage>();
            builder.Services.AddTransient<TimeRegisterRecordViewModel>();
            builder.Services.AddTransient<TimeRegisterRecordPage>();

            // ==================== Leave Request ====================
            builder.Services.AddTransient<LeaveRequestService>();
            builder.Services.AddTransient<LeaveRequestViewModel>();
            builder.Services.AddTransient<LeaveRequestPage>();

            // ==================== Incident Uploads ====================
            builder.Services.AddTransient<IncidentsUploadService>();
            builder.Services.AddTransient<IncidentUploadViewModel>();
            builder.Services.AddTransient<IncidentUploads>();

            // ==================== Custom Controls ====================
            // Removes the native border from entries with StyleId "BorderlessEntry"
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

        // ==================== Firebase (push notifications) ====================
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
                        CrossFirebase.Initialize(activity, () => Platform.CurrentActivity, firebaseSettings);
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