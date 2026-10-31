using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.Services.Account;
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

            builder.Services.AddHttpClient("ClockNestClient", client =>
            {
               // client.BaseAddress = new Uri("https://hatchdesk-001-site1.ftempurl.com/api/");
                client.BaseAddress = new Uri("https://localhost:7137/");
            });

            // Register biometric 
            builder.Services.AddSingleton<IBiometric>(BiometricAuthenticationService.Default);
            // Register HTTP client and login service
            builder.Services.AddScoped<AuthService>();
            builder.Services.AddTransient<ClockNestsApp.Services.Account.Security>();
            // Register ViewModel and Page
            builder.Services.AddScoped<LoginViewModels>();
            builder.Services.AddScoped<Login>();

#if DEBUG
            builder.Logging.AddDebug();
            #endif

            return builder.Build();
        }
    }
}
