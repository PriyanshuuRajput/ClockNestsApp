using ClockNestsApp.MVVM.Models.ClockingModels;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.Models.RingfencedCostCentreModels;
using ClockNestsApp.MVVM.Models.WeeklySummaryModels;
using ClockNestsApp.MVVM.ViewModels.OfflineDataViewModels;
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

        // Server can lag a few seconds before today's row / IsClockedIn reflects a clocking.
        // For this long after a successful clocking we trust the local state over server data.
        private static readonly TimeSpan ServerSyncGrace = TimeSpan.FromSeconds(20);

        private readonly DashboardService _dashboardService;
        private readonly UserContextService _userContextService;
        private readonly MobileAppLoginDetails _details;

        private MobileAppHomeScreen? _dashboardDetails;
        private List<WeeklySummary> _weeklySummary = new();

        private bool _isLoading;
        private bool _isClockInLoading;
        private string _errorMessage = string.Empty;
        private string _clockInMessage = string.Empty;
        private DateTime _lastClockActionUtc = DateTime.MinValue;

        public event PropertyChangedEventHandler? PropertyChanged;

        public ICommand RefreshCommand { get; }
        public ICommand SendNoteCommand { get; }

        public MobileAppViewModel(DashboardService dashboardService, MobileAppLoginDetails details, UserContextService userContextService)
        {
            _dashboardService = dashboardService;
            _userContextService = userContextService;
            _details = details;
            RefreshCommand = new Command(async () => await LoadDashboardAsync());
            SendNoteCommand = new Command(async () => await SendNoteAsync(), () => !IsNoteSending && !string.IsNullOrWhiteSpace(NoteText));
        }

        // ---------- Break ----------

        public async Task<bool> SubmitBreakStartAsync()
        {
            var result = await SubmitClockingAsync(ClockingType.BreakStart);
            return result == ClockInResult.Success;
        }
        public async Task<bool> SubmitBreakEndAsync()
        {
            var result = await SubmitClockingAsync(ClockingType.BreakEnd);
            return result == ClockInResult.Success;
        }

        // ---------- State ----------

        public string ClockInMessage
        {
            get => _clockInMessage;
            private set { _clockInMessage = value; OnPropertyChanged(); }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        public bool IsClockInLoading
        {
            get => _isClockInLoading;
            set { _isClockInLoading = value; OnPropertyChanged(); RaiseClockStateChanged(); }
        }

        public bool IsClockedIn => _userContextService.loggedInUser?.IsClockedIn == true;
        public bool CanClockIn => !IsClockedIn && !IsClockInLoading;
        public bool CanClockOut => IsClockedIn && !IsClockInLoading;

        private void RaiseClockStateChanged()
        {
            OnPropertyChanged(nameof(IsClockedIn));
            OnPropertyChanged(nameof(CanClockIn));
            OnPropertyChanged(nameof(CanClockOut));
            OnPropertyChanged(nameof(CheckInText));
            OnPropertyChanged(nameof(WorkRangeText));
            OnPropertyChanged(nameof(CheckOutText));
            OnPropertyChanged(nameof(BreakRangeText));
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
                RaiseClockStateChanged();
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

        // ---------- Date helpers ----------
        // Only converts when the value is explicitly marked UTC, so local/unspecified values are untouched.

        private static DateTime ToLocal(DateTime d) => d.Kind == DateTimeKind.Utc ? d.ToLocalTime() : d;
        private static DateTime LocalDate(DateTime d) => ToLocal(d).Date;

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
            .Where(x => LocalDate(x.ShiftDate!.Value) <= DateTime.Today)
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
            var date = LocalDate(x.ShiftDate!.Value);
            bool isToday = date == DateTime.Today;
            bool hasHours = x.Hours > 0;
            bool isRest = x.Contracted == 0 && !hasHours;
            bool isFuture = date > DateTime.Today && !hasHours && x.Contracted > 0;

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

        // ---------- Today ----------

        private WeeklySummary? Today => DailyWeeklySummary
            .FirstOrDefault(x => LocalDate(x.ShiftDate!.Value) == DateTime.Today);

        private DateTime? TodayStart => Today?.StartTime is DateTime s ? ToLocal(s) : null;
        private DateTime? TodayEnd => Today?.EndTime is DateTime e ? ToLocal(e) : null;

        // Falls back to the time we got from the clock-in response while the server row is catching up.
        private DateTime? StartToday =>
            TodayStart ?? (IsClockedIn ? _userContextService.loggedInUser?.ClockInTime : (DateTime?)null);

        public string ShiftText => Today == null ? "No shift today"
            : Today.ContractedMins == 0 ? (Today.RosterShiftCode ?? "Rest day")
            : $"Shift {Today.ShiftCode ?? Today.RosterShiftCode}";

        public string ExpectedOutText => Today?.ShiftEndTime is int m
            ? DateTime.Today.AddMinutes(m).ToString("hh:mm tt")
            : "--";

        public string CheckInText => StartToday?.ToString("hh:mm tt") ?? "Not clocked in";

        public string WorkRangeText
        {
            get
            {
                if (StartToday is not DateTime start) return "--";
                var end = IsClockedIn ? "now" : TodayEnd?.ToString("hh:mm tt") ?? "--";
                return $"{start:hh:mm tt} to {end}";
            }
        }

        public DateTime? LastClockingTime { get; private set; }

        public bool IsOnBreak => _userContextService.loggedInUser?.IsOnBreak == true;

        public DateTime? BreakStartLocal =>
            _userContextService.loggedInUser?.BreakStartTime is DateTime b ? ToLocal(b) : null;

        public string BreakRangeText => IsOnBreak && BreakStartLocal is DateTime s ? $"{s:hh:mm tt} to now" : "No break taken";

        public string CheckOutText
        {
            get
            {
                if (!IsClockedIn && TodayEnd is DateTime end && StartToday != null)
                    return end.ToString("hh:mm tt");

                return ExpectedOutText == "--" ? "--" : $"{ExpectedOutText} expected";
            }
        }

        // ---------- Notes ----------

        private string _noteText = string.Empty;
        private bool _isNoteSending;
        private string _noteStatus = string.Empty;
        private const int NoteMaxLength = 250;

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
            if (Connectivity.NetworkAccess != NetworkAccess.Internet)
            {
                ErrorMessage = string.Empty;
                RaiseClockStateChanged();
                return;
            }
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
                RaiseClockStateChanged();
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

            foreach (var r in WeeklySummary)
                System.Diagnostics.Debug.WriteLine(
                    $"WS day={r.Day} shiftDate={r.ShiftDate:O} kind={r.ShiftDate?.Kind} start={r.StartTime:O} end={r.EndTime:O} hours={r.Hours}");
            System.Diagnostics.Debug.WriteLine($"TODAY local={DateTime.Today:O} found={Today != null}");
        }

        public async Task<byte[]?> GetEmployeePhotoAsync()
        {
            var response = await _dashboardService.GetEmployeePhotoAsync(CreateRequest());

            if (response == null || response.HasAccessChanged)
                return null;

            return response.EmployeePhotoByteArray;
        }

        // ---------- Clocking ----------

        public enum ClockInResult { Failed, Success, NeedsCostCentre }

        private byte[]? _clockInPhoto;
        private (decimal Lat, decimal Lng)? _selectedCostCentreLocation;
        private List<RingfencedCostCentre> _ringfencedCostCentres = new();

        public List<RingfencedCostCentre> RingfencedCostCentres
        {
            get => _ringfencedCostCentres;
            private set { _ringfencedCostCentres = value; OnPropertyChanged(); }
        }

        public Task<ClockInResult> SubmitClockInAsync(byte[]? photo = null)
        {
            _clockInPhoto = photo;
            return SubmitClockingAsync(ClockingType.ClockIn);
        }

        public Task<ClockInResult> SubmitClockOutAsync() => SubmitClockingAsync(ClockingType.ClockOut);

        public Task<ClockInResult> ClockInAtCostCentreAsync(RingfencedCostCentre cc)
        {
            _selectedCostCentreLocation = (cc.Latitude, cc.Longitude);
            return SubmitClockingAsync(ClockingType.ClockIn);
        }

        private async Task<ClockInResult> SubmitClockingAsync(ClockingType type)
        {
            ClockInResult Fail(string msg) { ClockInMessage = msg; return ClockInResult.Failed; }

            try
            {
                if (_userContextService.EmployeeId == null) return Fail("Employee ID is missing.");

                bool isClockIn = type == ClockingType.ClockIn;
                bool isBreak = type is ClockingType.BreakStart or ClockingType.BreakEnd;

                if (isClockIn && IsClockedIn) return Fail("You are already clocked in.");
                if (!isClockIn && !IsClockedIn)
                    return Fail(isBreak ? "Clock in before using breaks." : "You are not clocked in.");

                LastClockingTime = null;

                bool onBreak = IsOnBreak;
                if (type == ClockingType.BreakStart && onBreak) return Fail("You are already on a break.");
                if (type == ClockingType.BreakEnd && !onBreak) return Fail("You are not on a break.");
                if (type == ClockingType.ClockOut && onBreak) return Fail("End your break before clocking out.");

                IsClockInLoading = true;

                var info = new ClockingInfo
                {
                    EmployeeId = _userContextService.EmployeeId.Value,
                    ClockingType = type,
                    ClockingDevice = ClockingDevice.SmartPhone
                };

                // Same order as the old app: geo tracking disabled -> no location,
                // else selected cost centre -> its coordinates, else the phone's GPS.
                bool usedCostCentre = false;

                if (IsGeoLocationTrackingDisabled())
                {
                    // send no location
                }
                else if (_selectedCostCentreLocation is { } cc)
                {
                    info.Latitude = cc.Lat;
                    info.Longitude = cc.Lng;
                    usedCostCentre = true;
                }
                else
                {
                    var loc = await GetLocationAsync();
                    if (loc.Error != null) return Fail(loc.Error);

                    info.Latitude = (decimal?)loc.Lat;
                    info.Longitude = (decimal?)loc.Lng;
                }

                var request = CreateRequest();
                request.MobileAppActionType = MobileAppActionType.Clocking;
                request.ClockingInfo = info;
                request.HasSelectedCostCentreAtClockIn = usedCostCentre;

                if (isClockIn && _clockInPhoto is { Length: > 0 } photo)
                {
                    request.PhotoBytes = photo;
                    request.SaveClockInPhotoForSpotCheck = true;
                }
                if (Connectivity.NetworkAccess != NetworkAccess.Internet)
                    return await SaveOfflineAsync(request, type);
                var response = await _dashboardService.SubmitInAsync(request);
                _selectedCostCentreLocation = null;   // reset after every call

                if (response == null) return Fail("No response received from server.");
                if (response.HasAccessChanged) return Fail("Your app access has changed. Please log in again.");

                // Server wants the user to pick a cost centre first (clock in only).
                // Keep the photo for the re-submit.
                if (isClockIn && response.RingfencedCostCentres?.Count > 0)
                {
                    RingfencedCostCentres = response.RingfencedCostCentres;
                    return ClockInResult.NeedsCostCentre;
                }

                var api = response.ApiResponse;
                if (api == null || !api.Status)
                    return Fail(BuildFailureMessage(api, type, info.Latitude != null));

                var time = response.ClockingTime ?? DateTime.Now;
                LastClockingTime = ToLocal(time);
                var user = _userContextService.loggedInUser;

                if (user != null)
                {
                    switch (type)
                    {
                        case ClockingType.ClockIn:
                            user.IsClockedIn = true; user.ClockInTime = time; break;
                        case ClockingType.ClockOut:
                            user.IsClockedIn = false; user.IsOnBreak = false; user.BreakStartTime = null; break;
                        case ClockingType.BreakStart:
                            user.IsOnBreak = true; user.BreakStartTime = time; break;
                        case ClockingType.BreakEnd:
                            user.IsOnBreak = false; user.BreakStartTime = null; break;
                    }
                }

                // Only a real clock in/out changes the session. Breaks must not touch it.
                if (!isBreak && user != null)
                {
                    if (isClockIn) { user.IsClockedIn = true; user.ClockInTime = time; }
                    else { user.IsClockedIn = false; }
                }

                // Protects the local state from a stale server response during the next reload.
                _lastClockActionUtc = DateTime.UtcNow;
                _clockInPhoto = null;
                RaiseClockStateChanged();

                ClockInMessage = type switch
                {
                    ClockingType.ClockIn => $"Clocked in at {time:hh:mm tt}",
                    ClockingType.ClockOut => $"Clocked out at {time:hh:mm tt}",
                    ClockingType.BreakStart => $"Break started at {time:hh:mm tt}",
                    _ => $"Break ended at {time:hh:mm tt}"
                };

                if (!response.IsUserMobileAppVersionLatest)
                    ClockInMessage += "\nA newer version of the app is available.";

                await LoadDashboardAsync();
                return ClockInResult.Success;
            }
            catch (Exception ex)
            {
                _selectedCostCentreLocation = null;
                _clockInPhoto = null;
                return Fail(ex.Message);
            }
            finally
            {
                IsClockInLoading = false;
            }
        }
        private async Task<ClockInResult> SaveOfflineAsync(MobileAppAction request, ClockingType type)
        {
            if (_details.MobileAppAccess?.Any(x => x.Id == (int)MobileAppAccessTypes.EnableOfflineData) != true)
            {
                ClockInMessage = "No internet connection.";
                return ClockInResult.Failed;
            }

            await OfflineDataViewModel.AddAsync(request);

            var time = DateTime.Now;
            LastClockingTime = time;

            if (_userContextService.loggedInUser is { } user)
            {
                switch (type)
                {
                    case ClockingType.ClockIn:
                        user.IsClockedIn = true; user.ClockInTime = time; break;
                    case ClockingType.ClockOut:
                        user.IsClockedIn = false; user.IsOnBreak = false; user.BreakStartTime = null; break;
                    case ClockingType.BreakStart:
                        user.IsOnBreak = true; user.BreakStartTime = time; break;
                    case ClockingType.BreakEnd:
                        user.IsOnBreak = false; user.BreakStartTime = null; break;
                }
            }

            _selectedCostCentreLocation = null;
            _clockInPhoto = null;
            RaiseClockStateChanged();
            ClockInMessage = $"Saved offline at {time:hh:mm tt}. Sync when you're online.";
            return ClockInResult.Success;
        }
        // ---------- Location ----------

        private record LocationResult(double? Lat, double? Lng, string? Error);

        private async Task<LocationResult> GetLocationAsync()
        {
            try
            {
                return await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                    if (status != PermissionStatus.Granted)
                        status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                    if (status != PermissionStatus.Granted)
                        return new LocationResult(null, null,
                            "Location permission is required. Please enable location and precise location in Settings.");

                    var loc = Connectivity.NetworkAccess == NetworkAccess.Internet
                        ? await Geolocation.Default.GetLocationAsync(
                            new GeolocationRequest(GeolocationAccuracy.High, TimeSpan.FromSeconds(10)))
                        : await Geolocation.Default.GetLastKnownLocationAsync();

                    if (loc == null) return new LocationResult(null, null, "Unable to get your location.");
                    if (loc.IsFromMockProvider) return new LocationResult(null, null, "Spoofed location detected.");

                    return new LocationResult(loc.Latitude, loc.Longitude, null);
                });
            }
            catch (FeatureNotSupportedException) { return new(null, null, "Location is not supported on this device."); }
            catch (FeatureNotEnabledException) { return new(null, null, "Please turn on location services and check your network coverage."); }
            catch (PermissionException) { return new(null, null, "Location permission denied."); }
            catch (Exception ex) { return new(null, null, ex.Message); }
        }

        private bool IsGeoLocationTrackingDisabled()
        {
            return _details.MobileAppAccess?.Any(x => x.Id == (int)MobileAppAccessTypes.DisableGeoLocationTracking) == true;
        }

        // ---------- Helpers ----------

        private MobileAppAction CreateRequest() => new()
        {
            UserId = _userContextService.UserId,
            EmployeeId = _userContextService.EmployeeId,
            CompanyId = _userContextService.CompanyId,
            MobileAppAccess = _userContextService.MobileAppAccess,
            MobileAppRecentVersionDetails = $"V {AppInfo.VersionString} on {DeviceInfo.Platform}"
        };
        private static string BuildFailureMessage(ApiResponse? api, ClockingType type, bool locationSent)
        {
            if (!string.IsNullOrWhiteSpace(api?.Reason))
                return api!.Reason!;

            string action = type switch
            {
                ClockingType.ClockIn => "clock in",
                ClockingType.ClockOut => "clock out",
                ClockingType.BreakStart => "break start",
                _ => "break end"
            };

            if (api?.IsClockingBlocked == true)
                return $"Your {action} was blocked. Please contact your manager.";

            return locationSent
                ? $"Your {action} was not accepted. You may be outside your allowed work location, or clocking may be restricted right now. Move to your work site and try again, or contact your manager."
                : $"Your {action} was not accepted. Please try again, or contact your manager.";
        }
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}