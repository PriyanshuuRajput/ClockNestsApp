
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.MVVM.Views.Account;
using ClockNestsApp.Services.Account;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.Shared;
using IconFont.Maui.FontAwesome;
using Microsoft.Extensions.Logging;
using MVVM.Views.Account;
using Plugin.Maui.Biometric;

namespace ClockNestsApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .UseFontAwesome()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });
            builder.Services.AddTransient<AuthTokenHandler>();
            builder.Services.AddHttpClient("ClockNestClient", client =>
            {
                // Production API
                client.BaseAddress = new Uri("https://hatchdesk-001-site1.ftempurl.com/api/");

                // Local API
               // client.BaseAddress = new Uri("https://localhost:7137/");
            }).AddHttpMessageHandler<AuthTokenHandler>();

            // Biometric
            builder.Services.AddSingleton<IBiometric>(
                BiometricAuthenticationService.Default);

            // Services
            builder.Services.AddTransient<AuthService>();
            builder.Services.AddTransient<DashboardService>();
            builder.Services.AddTransient<ClockNestsApp.Services.Account.Security>();
            //builder.Services.AddSingleton<DeepLinkService>();
            //builder.Services.AddSingleton<ResetLinkHandler>();

            // Login
            builder.Services.AddTransient<LoginViewModels>();
            builder.Services.AddTransient<Login>();

            // Forgot Password
            builder.Services.AddTransient<ForgotPasswordViewModel>();
            builder.Services.AddTransient<Forgot>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
