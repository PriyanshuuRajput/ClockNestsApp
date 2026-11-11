
using ClockNestsApp.Services.Account;
using ClockNestsApp.Services.Shared;
using Microsoft.Extensions.DependencyInjection;
using MVVM.Views.Account;

namespace ClockNestsApp
{
    public partial class App : Application
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly DeepLinkService _deepLinkService;
        private readonly ResetLinkHandler _resetLinkHandler;

        public App(IServiceProvider serviceProvider,DeepLinkService deepLinkService,ResetLinkHandler resetLinkHandler)
        {
            InitializeComponent();
            _serviceProvider = serviceProvider;
            _deepLinkService = deepLinkService;
            _resetLinkHandler = resetLinkHandler;
            _deepLinkService.LinkReceived += OnLinkReceived;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var loginPage = _serviceProvider.GetRequiredService<Login>();

            var window = new Window(new NavigationPage(loginPage));

            var pendingUri =
                _deepLinkService.ConsumePendingLink();

            if (pendingUri != null)
            {
                MainThread.BeginInvokeOnMainThread(
                    () => OnLinkReceived(pendingUri));
            }

            return window;
        }

        private async void OnLinkReceived(Uri uri)
        {
            await _resetLinkHandler.HandleAsync(uri);
        }
    }
}