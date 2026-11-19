using ClockNestsApp.MVVM.Models.ClockingModels;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.Services.Dashboard;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace ClockNestsApp.MVVM.ViewModels.MobileAppViewModels
{
    public class MobileAppViewModel : INotifyPropertyChanged
    {
        private readonly DashboardService _dashboardService;
        private readonly MobileAppLoginDetails _details;
        private readonly List<MobileAppAccessType> _mobileAppAccess;
        private MobileAppHomeScreen? _dashboardDetails;
        private bool _isLoading;
        private readonly string _token;
        private string _errorMessage = string.Empty;
        public bool IsClockInLoading { get; set; }
        public string ClockInMessage { get; private set; } = string.Empty;

        public event PropertyChangedEventHandler? PropertyChanged;

        public MobileAppHomeScreen? DashboardDetails
        {
            get => _dashboardDetails;
            set
            {
                _dashboardDetails = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HolidayBalance));
                OnPropertyChanged(nameof(SickBalance));
                OnPropertyChanged(nameof(AbsenceBalance));
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set
            {
                _errorMessage = value;
                OnPropertyChanged();
            }
        }
        public string HolidayBalance => DashboardDetails == null ? "0" : (DashboardDetails.HolidayEntitlement - DashboardDetails.HolidayBooked).ToString("0.##");

        public string SickBalance => DashboardDetails == null ? "0" : (DashboardDetails.SickEntitlement - DashboardDetails.SickBooked).ToString("0.##");

        public string AbsenceBalance => DashboardDetails == null ? "0" : (DashboardDetails.AbsenceEntitlement - DashboardDetails.AbsenceBooked).ToString("0.##");
        public ICommand RefreshCommand { get; }

        public MobileAppViewModel(DashboardService dashboardService,MobileAppLoginDetails details)
        {
            _dashboardService = dashboardService;
            _details = details;

            _mobileAppAccess = new List<MobileAppAccessType>();

            _token = string.Empty;

            RefreshCommand = new Command(async () => await LoadDashboardAsync());
        }
        public Task<bool> SubmitClockInAsync() => SubmitClockingAsync(ClockingType.ClockIn);
        public Task<bool> SubmitClockOutAsync() => SubmitClockingAsync(ClockingType.ClockOut);
        public async Task LoadDashboardAsync()
        {
            try
            {
                IsLoading = true;
                ErrorMessage = string.Empty;

                var request = new MobileAppAction
                {
                    UserId = _details.UserId,
                    EmployeeId = _details.EmployeeId,
                    MobileAppAccess = _mobileAppAccess
                };

                var response = await _dashboardService.GetDashboardDetailsAsync(request);

                if (response == null)
                    throw new Exception("Something went wrong with the response.");

                if (response.HasAccessChanged)
                {
                    ErrorMessage = "Your app access has changed. Please log in again.";
                    DashboardDetails = null;
                    return;
                }

                DashboardDetails = response.MobileAppHomeScreen;
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task<bool> SubmitClockingAsync(ClockingType type)
        {
            bool isClockIn = type == ClockingType.ClockIn;

            try
            {
                if (_details.EmployeeId == null)
                {
                    ClockInMessage = "Employee ID is missing.";
                    return false;
                }

                if (isClockIn && _details.IsClockedIn)
                {
                    ClockInMessage = "You are already clocked in.";
                    return false;
                }

                if (!isClockIn && !_details.IsClockedIn)
                {
                    ClockInMessage = "You are not clocked in.";
                    return false;
                }

                IsClockInLoading = true;
                OnPropertyChanged(nameof(IsClockInLoading));
                var (lat, lng) = await GetLocationAsync();
                var request = new MobileAppAction
                {
                    UserId = _details.UserId,
                    EmployeeId = _details.EmployeeId,
                    CompanyId = _details.CompanyId,
                    MobileAppAccess = _mobileAppAccess,

                    ClockingInfo = new ClockingInfo
                    {
                        EmployeeId = _details.EmployeeId.Value,
                        ClockingType = type,
                        Latitude = lat.HasValue ? (decimal?)lat.Value : null,
                        Longitude = lng.HasValue ? (decimal?)lng.Value : null,
                        ClockingDevice = ClockingDevice.SmartPhone
                    }
                };

                var response = await _dashboardService.SubmitInAsync(request);

                if (response == null)
                {
                    ClockInMessage = "No response received from server.";
                    return false;
                }

                if (response.HasAccessChanged)
                {
                    ClockInMessage = "Your app access has changed. Please log in again.";
                    return false;
                }

                var time = response.ClockingTime ?? DateTime.Now;

                _details.IsClockedIn = isClockIn;
                if (isClockIn)
                    _details.ClockInTime = time;

                ClockInMessage = isClockIn
                    ? $"Clocked in at {time:hh:mm tt}"
                    : $"Clocked out at {time:hh:mm tt}";

                return true;
            }
            catch (Exception ex)
            {
                ClockInMessage = ex.Message;
                return false;
            }
            finally
            {
                IsClockInLoading = false;
                OnPropertyChanged(nameof(IsClockInLoading));
            }
        }
        private async Task<(double? Lat, double? Lng)> GetLocationAsync()
        {
            try
            {
                return await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                    if (status != PermissionStatus.Granted)
                        status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

                    if (status != PermissionStatus.Granted)
                        return ((double?)null, (double?)null);

                    var loc = await Geolocation.Default.GetLastKnownLocationAsync();
                    if (loc == null || (DateTimeOffset.Now - loc.Timestamp) > TimeSpan.FromMinutes(2))
                    {
                        loc = await Geolocation.Default.GetLocationAsync(
                            new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10)));
                    }

                    return (loc?.Latitude, loc?.Longitude);
                });
            }
            catch (Exception)   
            {
                return (null, null);
            }
        }
        public async Task<byte[]?> GetEmployeePhotoAsync()
        {
            var request = new MobileAppAction
            {
                UserId = _details.UserId,
                EmployeeId = _details.EmployeeId,
                MobileAppAccess = _mobileAppAccess
            };

            var response = await _dashboardService.GetEmployeePhotoAsync(request);

            if (response == null || response.HasAccessChanged)
                return null;

            return response.EmployeePhotoByteArray;
        }
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}