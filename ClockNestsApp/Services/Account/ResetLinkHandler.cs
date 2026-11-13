//using ClockNestsApp.MVVM.Views.Account;

//namespace ClockNestsApp.Services.Account
//{
//    public class ResetLinkHandler
//    {
//        private readonly IServiceProvider _services;

//        public ResetLinkHandler(IServiceProvider services)
//        {
//            _services = services;
//        }

//        public async Task HandleAsync(Uri uri)
//        {
//            if (uri.Host != "hatchdesk-001-site1.ftempurl.com")
//                return;

//            var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

//            if (segments.Length != 3 || segments[0] != "reset-password" || !int.TryParse(segments[2], out int userId))
//                return;

//            var authCode = Uri.UnescapeDataString(segments[1]);

//            if (string.IsNullOrWhiteSpace(authCode))
//                return;

//            try
//            {
//                var authService = _services.GetRequiredService<AuthService>();

//                var data = await authService.PasswordReset(authCode, userId);

//                if (data == null)
//                {
//                    await MainThread.InvokeOnMainThreadAsync(async () =>
//                        await Application.Current!.Windows[0].Page!
//                            .DisplayAlertAsync("Invalid Link","This password reset link is invalid or expired.","OK"));
//                    return;
//                }

//                await MainThread.InvokeOnMainThreadAsync(async () =>
//                {
//                    var page = _services.GetRequiredService<ResetPassword>();

//                    await page.InitializeAsync(data);

//                    var currentPage = Application.Current!.Windows[0].Page;

//                    if (currentPage is NavigationPage navigationPage)
//                        await navigationPage.Navigation.PushAsync(page);
//                    else
//                        await currentPage!.Navigation.PushAsync(page);
//                });
//            }
//            catch (Exception ex)
//            {
//                await MainThread.InvokeOnMainThreadAsync(async () =>
//                    await Application.Current!.Windows[0].Page!
//                        .DisplayAlertAsync("Error", ex.Message, "OK"));
//            }
//        }
//    }
//}
