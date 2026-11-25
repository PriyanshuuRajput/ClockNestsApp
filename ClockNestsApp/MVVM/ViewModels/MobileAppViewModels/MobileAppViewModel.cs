using ClockNestsApp.MVVM.Models.ClockingModels;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.Models.WeeklySummaryModels;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.Shared;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace ClockNestsApp.MVVM.ViewModels.MobileAppViewModels
{
    public class MobileAppViewModel : INotifyPropertyChanged
    {
        private const double WeeklyTarget = 40;

        private readonly DashboardService _dashboardService;
        private readonly UserContextService _userContextService;
        private readonly MobileAppLoginDetails _details;

        private MobileAppHomeScreen? _dashboardDetails;
        private List<WeeklySummary> _weeklySummary = new();

        private bool _isLoading;
        private bool _isClockInLoading;
        private string _errorMessage = string.Empty;

        public event PropertyChangedEventHandler? PropertyChanged;

        public ICommand RefreshCommand { get; }
        public string ClockInMessage { get; private set; } = string.Empty;

        public MobileAppViewModel(DashboardService dashboardService, MobileAppLoginDetails details, UserContextService userContextService)
        {
            _dashboardService = dashboardService;
            _userContextService = userContextService;
            _details = details;
            RefreshCommand = new Command(async () => await LoadDashboardAsync());
            SendNoteCommand = new Command( async () => await SendNoteAsync(), () => !IsNoteSending && !string.IsNullOrWhiteSpace(NoteText));
        }

        // ---------- State ----------

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        public bool IsClockInLoading
        {
            get => _isClockInLoading;
            set { _isClockInLoading = value; OnPropertyChanged(); }
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set { _errorMessage = value; OnPropertyChanged(); }
        }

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

        public List<WeeklySummary> WeeklySummary
        {
            get => _weeklySummary;
            set
            {
                _weeklySummary = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DailyWeeklySummary));
                OnPropertyChanged(nameof(WeekHours));
                OnPropertyChanged(nameof(WeekBars));
                OnPropertyChanged(nameof(WeekTotalDisplay));
                OnPropertyChanged(nameof(WeekVariance));
                OnPropertyChanged(nameof(VarianceBg));
                OnPropertyChanged(nameof(VarianceFg));
                OnPropertyChanged(nameof(ShiftText));
                OnPropertyChanged(nameof(ExpectedOutText));
                OnPropertyChanged(nameof(CheckInText));
                OnPropertyChanged(nameof(WorkRangeText));
                OnPropertyChanged(nameof(CheckOutText));
                OnPropertyChanged(nameof(WeekProgress));
                OnPropertyChanged(nameof(TargetLineMargin));

            }
        }

        // ---------- Balances ----------

        public string HolidayBalance => DashboardDetails == null ? "0"
            : (DashboardDetails.HolidayEntitlement - DashboardDetails.HolidayBooked).ToString("0.##");

        public string SickBalance => DashboardDetails == null ? "0"
            : (DashboardDetails.SickEntitlement - DashboardDetails.SickBooked).ToString("0.##");

        public string AbsenceBalance => DashboardDetails == null ? "0"
            : (DashboardDetails.AbsenceEntitlement - DashboardDetails.AbsenceBooked).ToString("0.##");

        // ---------- Week chart ----------

        public List<WeeklySummary> DailyWeeklySummary => WeeklySummary
            .Where(x => x.ShiftDate.HasValue && x.Day != "Total")
            .OrderBy(x => x.ShiftDate)
            .Take(7)
            .ToList();

        public string WeekHours => WeeklySummary.LastOrDefault()?.HoursDisplay ?? "0h 00m";

        public string WeekTargetText => $"of {WeeklyTarget:0}h target";

        private double WeekTotal => DailyWeeklySummary.Sum(x => x.Hours);

        private double MaxWeeklyHours => Math.Max(8, DailyWeeklySummary.Select(x => x.Hours).DefaultIfEmpty(0).Max());

        public string WeekTotalDisplay
        {
            get
            {
                var t = TimeSpan.FromHours(WeekTotal);
                return $"{(int)t.TotalHours}h {t.Minutes:00}m";
            }
        }

        private double WeekDiff => WeekTotal - DailyWeeklySummary
            .Where(x => x.ShiftDate!.Value.Date <= DateTime.Today)
            .Sum(x => x.Contracted);

        public string WeekVariance
        {
            get
            {
                var t = TimeSpan.FromHours(Math.Abs(WeekDiff));
                if ((int)t.TotalMinutes == 0) return "On target";
                var text = $"{(int)t.TotalHours}h {t.Minutes:00}m";
                return WeekDiff >= 0 ? $"{text} ahead" : $"{text} behind";
            }
        }
        public double WeekProgress => Math.Min(1, WeekTotal / WeeklyTarget);
        public Thickness TargetLineMargin => new(0, 0, 0, 8 / MaxWeeklyHours * 70 + 19);
        public Color VarianceBg => WeekDiff >= 0 ? Color.FromArgb("#DDF3EA") : Color.FromArgb("#FFF0D9");
        public Color VarianceFg => WeekDiff >= 0 ? Color.FromArgb("#159568") : Color.FromArgb("#E49A24");
        public List<WeekDayBar> WeekBars => DailyWeeklySummary.Select(x =>
        {
            var date = x.ShiftDate!.Value;
            bool isToday = date.Date == DateTime.Today;
            bool hasHours = x.Hours > 0;
            bool isRest = x.Contracted == 0 && !hasHours;
            bool isFuture = date.Date > DateTime.Today && !hasHours && x.Contracted > 0;

            double scale = 70 / MaxWeeklyHours;
            double overtime = (x.OvertimeMins ?? 0) / 60.0;
            double worked = Math.Max(0, x.Hours - overtime);

            return new WeekDayBar
            {
                Day = date.ToString("ddd"),
                HoursText = hasHours ? x.HoursDisplay : "–",
                BarHeight = hasHours ? Math.Max(4, worked * scale) : (isFuture ? 0 : 4),
                OvertimeHeight = overtime > 0 ? Math.Max(3, overtime * scale) : 0,
                GhostHeight = isFuture ? x.Contracted * scale : 0,
                IsGhost = isFuture,
                IsRest = isRest,
                BarColor = isToday ? Color.FromArgb("#168FAE")
                         : hasHours ? Color.FromArgb("#9ED8E6")
                         : Color.FromArgb("#E4ECF3"),
                DayColor = isToday ? Color.FromArgb("#168FAE") : Color.FromArgb("#78899A"),
                DayFont = isToday ? FontAttributes.Bold : FontAttributes.None
            };
        }).ToList();
        private WeeklySummary? Today => DailyWeeklySummary.FirstOrDefault(x => x.ShiftDate!.Value.Date == DateTime.Today);

        public string ShiftText => Today == null ? "No shift today"
            : Today.ContractedMins == 0 ? (Today.RosterShiftCode ?? "Rest day")
            : $"Shift {Today.ShiftCode ?? Today.RosterShiftCode}";
        public string ExpectedOutText => Today?.ShiftEndTime is int m
            ? DateTime.Today.AddMinutes(m).ToString("hh:mm tt")
            : "--";

        public string CheckInText => Today?.StartTime?.ToString("hh:mm tt") ?? "Not clocked in";

        public string WorkRangeText
        {
            get
            {
                if (Today?.StartTime is not DateTime start) return "--";
                bool clockedIn = _userContextService.loggedInUser?.IsClockedIn == true;
                var end = clockedIn ? "now" : Today.EndTime?.ToString("hh:mm tt") ?? "--";
                return $"{start:hh:mm tt} to {end}";
            }
        }

        public string BreakRangeText => "No break taken";
        public string CheckOutText
        {
            get
            {
                bool clockedIn = _userContextService.loggedInUser?.IsClockedIn == true;

                if (!clockedIn && Today?.EndTime is DateTime end && Today.StartTime != null)
                    return end.ToString("hh:mm tt");            

                return ExpectedOutText == "--" ? "--" : $"{ExpectedOutText} expected";
            }
        }

        private string _noteText = string.Empty;
        private bool _isNoteSending;
        private string _noteStatus = string.Empty;
        private const int NoteMaxLength = 250;
        public ICommand SendNoteCommand { get; }

        public string NoteText
        {
            get => _noteText;
            set
            {
                _noteText = value ?? string.Empty;
                OnPropertyChanged();
                OnPropertyChanged(nameof(NoteCounter));
                ((Command)SendNoteCommand).ChangeCanExecute();
            }
        }

        public bool IsNoteSending
        {
            get => _isNoteSending;
            private set
            {
                _isNoteSending = value;
                OnPropertyChanged();
                ((Command)SendNoteCommand).ChangeCanExecute();
            }
        }

        public string NoteStatus
        {
            get => _noteStatus;
            private set
            {
                _noteStatus = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasNoteStatus));
            }
        }

        public bool HasNoteStatus => !string.IsNullOrEmpty(NoteStatus);
        public string NoteCounter => $"{NoteText.Length}/{NoteMaxLength}";

        public async Task SendNoteAsync()
        {
            var text = NoteText.Trim();
            if (text.Length == 0) return;

            try
            {
                IsNoteSending = true;
                NoteStatus = string.Empty;

                var request = CreateRequest();
                request.MobileAppActionType = MobileAppActionType.SendNote;
                request.Notes = text;

                var response = await _dashboardService.SubmitInAsync(request);

                if (response == null) { NoteStatus = "No response received from server."; return; }
                if (response.HasAccessChanged) { NoteStatus = "Your app access has changed. Please log in again."; return; }
                if (response.NotesAdded != true) { NoteStatus = "Your note could not be saved. Please try again."; return; }

                NoteText = string.Empty;
                NoteStatus = "Note sent.";
            }
            catch (Exception ex)
            {
                NoteStatus = ex.Message;
            }
            finally
            {
                IsNoteSending = false;
            }
        }

        // ---------- Loading ----------

        public async Task LoadDashboardAsync()
        {
            try
            {
                IsLoading = true;
                ErrorMessage = string.Empty;

                var response = await _dashboardService.GetDashboardDetailsAsync(CreateRequest());

                if (response == null)
                    throw new Exception("Something went wrong with the response.");

                if (response.HasAccessChanged)
                {
                    ErrorMessage = "Your app access has changed. Please log in again.";
                    DashboardDetails = null;
                    return;
                }

                DashboardDetails = response.MobileAppHomeScreen;
                await LoadWeeklySummaryAsync();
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

        public async Task LoadWeeklySummaryAsync()
        {
            var request = CreateRequest();
            request.TimesheetWeekIncrement = 0;

            var response = await _dashboardService.GetWeeklySummaryAsync(request);

            if (response == null)
                throw new Exception("Unable to load weekly summary.");

            if (response.HasAccessChanged)
                throw new Exception("Your app access has changed. Please log in again.");

            WeeklySummary = response.WeeklySummary ?? new List<WeeklySummary>();
        }

        public async Task<byte[]?> GetEmployeePhotoAsync()
        {
            var response = await _dashboardService.GetEmployeePhotoAsync(CreateRequest());

            if (response == null || response.HasAccessChanged)
                return null;

            return response.EmployeePhotoByteArray;
        }

        // ---------- Clocking ----------

        public Task<bool> SubmitClockInAsync() => SubmitClockingAsync(ClockingType.ClockIn);
        public Task<bool> SubmitClockOutAsync() => SubmitClockingAsync(ClockingType.ClockOut);
        public Task<bool> SubmitBreakStartAsync() => SubmitClockingAsync(ClockingType.BreakStart);
        public Task<bool> SubmitBreakEndAsync() => SubmitClockingAsync(ClockingType.BreakEnd);

        private async Task<bool> SubmitClockingAsync(ClockingType type)
        {
            bool isClockIn = type == ClockingType.ClockIn;

            try
            {
                if (_userContextService.EmployeeId == null)
                {
                    ClockInMessage = "Employee ID is missing.";
                    return false;
                }

                bool isClockedIn = _userContextService.loggedInUser?.IsClockedIn == true;

                if (isClockIn && isClockedIn)
                {
                    ClockInMessage = "You are already clocked in.";
                    return false;
                }

                if (!isClockIn && !isClockedIn)
                {
                    ClockInMessage = "You are not clocked in.";
                    return false;
                }

                IsClockInLoading = true;

                double? lat = null;
                double? lng = null;

                if (isClockIn && !IsGeoLocationTrackingDisabled())
                {
                    var location = await GetLocationAsync();

                    lat = location.Lat;
                    lng = location.Lng;

                    if (!lat.HasValue || !lng.HasValue)
                    {
                        ClockInMessage = "Location permission is required to clock in. Please enable location and precise location in Settings.";
                        return false;
                    }
                }

                var request = CreateRequest();

                //if (isClockIn && IsFacialRecognitionEnabled() && IsFacialRecognitionOnClockInEnabled())
                //{
                //    var photoBytes = await CaptureClockInPhotoAsync();

                //    if (photoBytes == null)
                //    {
                //        ClockInMessage = "Clock-in photo is required.";
                //        return false;
                //    }

                //    request.PhotoBytes = photoBytes;
                //}
                request.ClockingInfo = new ClockingInfo
                {
                    EmployeeId = _userContextService.EmployeeId.Value,
                    ClockingType = type,
                    Latitude = lat.HasValue ? (decimal?)lat.Value : null,
                    Longitude = lng.HasValue ? (decimal?)lng.Value : null,
                    ClockingDevice = ClockingDevice.SmartPhone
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
                var currentUser = _userContextService.loggedInUser;

                if (currentUser != null)
                {

                    if (type == ClockingType.ClockIn)
                    {
                        currentUser.IsClockedIn = true;
                        currentUser.ClockInTime = time;
                    }
                    else if (type == ClockingType.ClockOut)
                    {
                        currentUser.IsClockedIn = false;
                    }
                }

                ClockInMessage = type switch
                {
                    ClockingType.ClockIn => $"Clocked in at {time:hh:mm tt}",
                    ClockingType.ClockOut => $"Clocked out at {time:hh:mm tt}",
                    ClockingType.BreakStart => $"Break started at {time:hh:mm tt}",
                    ClockingType.BreakEnd => $"Break ended at {time:hh:mm tt}",
                    _ => string.Empty
                };
                await LoadDashboardAsync();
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
                    {
                        status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                    }

                    if (status != PermissionStatus.Granted)
                        return ((double?)null, (double?)null);

                    var location = await Geolocation.Default.GetLocationAsync(
                        new GeolocationRequest(
                            GeolocationAccuracy.High,
                            TimeSpan.FromSeconds(10)));

                    return (location?.Latitude, location?.Longitude);
                });
            }
            catch
            {
                return (null, null);
            }
        }
        private bool IsGeoLocationTrackingDisabled()
        {
            return _details.MobileAppAccess?.Any(x =>x.Id == (int)ClockNestsApp.MVVM.Models.Enums.MobileAppAccessType.DisableGeoLocationTracking) == true;
        }
        //private bool IsFacialRecognitionEnabled()
        //{
        //    return _details.MobileAppAccess?.Any(x =>x.Id == (int)ClockNestsApp.MVVM.Models.Enums.MobileAppAccessType.EnableFacialRecognition) == true;
        //}

        //private bool IsFacialRecognitionOnClockInEnabled()
        //{
        //    return _details.MobileAppAccess?.Any(x =>x.Id == (int)ClockNestsApp.MVVM.Models.Enums.MobileAppAccessType.EnableFacialRecognitionOnClockIn) == true;
        //}

        //private async Task<byte[]?> CaptureClockInPhotoAsync()
        //{
        //    try
        //    {
        //        var photo = await MediaPicker.Default.CapturePhotoAsync();

        //        if (photo == null)
        //            return null;

        //        using var stream = await photo.OpenReadAsync();
        //        using var memoryStream = new MemoryStream();

        //        await stream.CopyToAsync(memoryStream);
        //        return memoryStream.ToArray();
        //    }
        //    catch (Exception ex)
        //    {
        //        ClockInMessage = $"Unable to capture photo: {ex.Message}";
        //        return null;
        //    }
        //}

        private async Task<bool> SendClockInPhotoAsync(byte[] photoBytes)
        {
            var photoRequest = CreateRequest();

            photoRequest.MobileAppActionType = MobileAppActionType.SendClockInPhoto;
            photoRequest.PhotoBytes = photoBytes;

            var photoResponse = await _dashboardService.SubmitInAsync(photoRequest);

            return photoResponse?.ClockInPhotoSent == true;
        }

        // ---------- Helpers ----------

        private MobileAppAction CreateRequest() => new()
        {
            UserId = _userContextService.UserId,
            EmployeeId = _userContextService.EmployeeId,
            CompanyId = _userContextService.CompanyId,
            MobileAppAccess = _userContextService.MobileAppAccess
        };

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}