using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.MVVM.ViewModels.FaceRegisterViewModels;
using ClockNestsApp.MVVM.ViewModels.MobileAppViewModels;
using ClockNestsApp.MVVM.Views.Home.FaceRegister;
using ClockNestsApp.Services.Account;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.FaceRecognition;
using ClockNestsApp.Services.Shared;
using IconFont.Maui.FontAwesome;
using MVVM.Views.Account;
using ClockNestsApp.MVVM.Models.Enums;

namespace ClockNestsApp.MVVM.Views.Home.More;

public partial class More : ContentPage
{
    private readonly DashboardService _dashboardService;
    private readonly UserContextService _userContextService;
    private readonly FaceService _faceService;
    private readonly BiometricService _biometric;
    private bool _syncingSwitch;

    public More(DashboardService dashboardService, UserContextService userContextService, FaceService faceService, BiometricService biometric)
    {
        InitializeComponent();
        _dashboardService = dashboardService;
        _userContextService = userContextService;
        _faceService = faceService;
        _biometric = biometric;
        FaceRegisterMenu.Clicked += FaceRegisterMenu_Clicked;
        SignOutMenu.Clicked += OnSignOutClicked;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        ApplyPermissions();
        var user = _userContextService.loggedInUser;
        var name = user?.EmployeeName?.Trim();
        if (string.IsNullOrEmpty(name)) name = "Employee";

        EmployeeName.Text = name;
        Initials.Text = string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                          .Take(2).Select(p => char.ToUpper(p[0])));
        EmployeeRole.Text = user is null ? "" : $"Employee ID: {user.EmployeeId}";
        RegionLabel.Text = new RegionViewModel().CurrentRegionTextDisplay;
        CostCentreLabel.Text = new CostCentreViewModel(_userContextService).CurrentText;
        VersionLabel.Text = $"ClockNests {AppInfo.VersionString}";

        await LoadBiometricAsync();
        await LoadPhotoAsync();
    }
    private bool Has(MobileAppAccessTypes type) =>
    _userContextService.loggedInUser?.MobileAppAccess?.Any(x => x.Id == (int)type) == true;

    private void ApplyPermissions()
    {
        //PayrollMenu.IsVisible = !Has(MobileAppAccessTypes.HidePayslips);
        //HolidaysMenu.IsVisible = !Has(MobileAppAccessTypes.HideHolidays);
        //DocumentsMenu.IsVisible = !Has(MobileAppAccessTypes.HideUpload);
        IncidentsMenu.IsVisible = !Has(MobileAppAccessTypes.HideIncident);
        AnnouncementsMenu.IsVisible = !Has(MobileAppAccessTypes.HideAnnoucements);
        CostCentreMenu.IsVisible = !Has(MobileAppAccessTypes.HideChangeCostCentre);

        FaceRegisterMenu.IsVisible = Has(MobileAppAccessTypes.EnableFacialRecognition)
                                  || Has(MobileAppAccessTypes.EnableFacialRecognitionOnClockIn);

        var rows = WorkMenu.Children.OfType<MenuRow>().Where(r => r.IsVisible).ToList();
        foreach (var row in rows) row.ShowDivider = row != rows[^1];

        WorkCaption.IsVisible = WorkCard.IsVisible = rows.Count > 0;
    }
    private async Task LoadBiometricAsync()
    {
        try
        {
            var available = await BiometricService.IsAvailableAsync();
            BiometricRow.IsVisible = BiometricDivider.IsVisible = available;
            SetBiometricSwitch(available && await _biometric.IsEnabledAsync());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"MORE BIOMETRIC ERROR: {ex}");
        }
    }

    private void SetBiometricSwitch(bool on)
    {
        _syncingSwitch = true;
        BiometricSwitch.IsToggled = on;
        _syncingSwitch = false;
    }

    private async void OnBiometricToggled(object? sender, ToggledEventArgs e)
    {
        if (_syncingSwitch) return;
        BiometricSwitch.IsEnabled = false;

        try
        {
            if (!e.Value)
            {
                _biometric.Disable();
                _ = ToastView.ShowInfoAsync("Biometric sign-in is off.");
            }
            else if (!_biometric.CanEnable)
            {
                SetBiometricSwitch(false);
                _ = ToastView.ShowWarningAsync("Sign out and sign in with your password first.");
            }
            else if (await _biometric.EnableAsync())
            {
                _ = ToastView.ShowSuccessAsync("Biometric sign-in is on.");
            }
            else
            {
                SetBiometricSwitch(false);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"MORE BIOMETRIC ERROR: {ex}");
            SetBiometricSwitch(!e.Value);
            _ = ToastView.ShowErrorAsync("Couldn't change biometric sign-in. Please try again.");
        }
        finally
        {
            BiometricSwitch.IsEnabled = true;
        }
    }

    private async Task LoadPhotoAsync()
    {
        try
        {
            if (_userContextService.loggedInUser is not { } details) return;

            var viewModel = new MobileAppViewModel(_dashboardService, details, _userContextService);
            var bytes = await viewModel.GetEmployeePhotoAsync();
            System.Diagnostics.Debug.WriteLine($"MORE PHOTO BYTES: {bytes?.Length ?? 0}");

            if (bytes is { Length: > 0 })
            {
                Photo.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
                Initials.IsVisible = false;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"MORE PHOTO ERROR: {ex}");
        }
    }

    private async void FaceRegisterMenu_Clicked(object? sender, EventArgs e)
    {
        try
        {
            var details = _userContextService.loggedInUser;
            if (details == null)
            {
                _ = ToastView.ShowErrorAsync("No logged-in user found.");
                return;
            }

            if (details.EmployeeId <= 0)
            {
                _ = ToastView.ShowErrorAsync("Invalid employee ID.");
                return;
            }

            var faceRegisterViewModel = new FaceRegisterViewModel(_dashboardService, _userContextService, details, _faceService);
            var page = new FaceRegisterPage(faceRegisterViewModel, async () =>
            {
                await Navigation.PopModalAsync();
                _ = ToastView.ShowSuccessAsync("Face registration completed successfully.");
            },
            async () =>
            {
                await Navigation.PopModalAsync();
                _ = ToastView.ShowInfoAsync("Face registration was cancelled.");
            });

            await Navigation.PushModalAsync(page);
        }
        catch (Exception ex)
        {
            _ = ToastView.ShowErrorAsync($"An error occurred: {ex.Message}");
        }
    }

    private async void OnSignOutClicked(object? sender, EventArgs e)
    {
        try
        {
            bool ok = await ConfirmationView.ShowAsync(new PopupOptions
            {
                Tone = PopupTone.Danger,
                Icon = FontAwesomeSolid.ArrowRightFromBracket,
                Title = "Sign out of ClockNests?",
                Message = $"{EmployeeName.Text} · You'll need to sign in again to check in.",
                PrimaryText = "Sign out",
                PrimaryIcon = FontAwesomeSolid.ArrowRightFromBracket,
                SecondaryText = "Stay signed in"
            });
            if (!ok) return;

            BottomBar.SetClockedIn(false);
            var services = Application.Current!.Handler!.MauiContext!.Services;
            services.GetRequiredService<AuthService>().Logout();

            var loginPage = services.GetRequiredService<Login>();
#if ANDROID
            Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.SetBackgroundDrawable(
                new Android.Graphics.Drawables.ColorDrawable(Android.Graphics.Color.ParseColor("#0B2A43")));
#endif
            Application.Current!.Windows[0].Page = new NavigationPage(loginPage);
        }
        catch (Exception ex)
        {
            _ = ToastView.ShowErrorAsync($"Couldn't sign out: {ex.Message}");
        }
    }
}