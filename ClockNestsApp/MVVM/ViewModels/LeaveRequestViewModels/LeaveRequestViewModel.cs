using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models.AbsenteeRecordModels;
using ClockNestsApp.MVVM.Models.ClockingModels;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.Holiday;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.Services.LeaveRequest;
using ClockNestsApp.Services.Shared;
using IconFont.Maui.FontAwesome;
using System.Windows.Input;

namespace ClockNestsApp.MVVM.ViewModels.LeaveRequestViewModels
{
    public class EntitlementRow
    {
        public string Type { get; set; } = "";
        public string Booked { get; set; } = "";
        public string Remaining { get; set; } = "";
    }

    public class LeaveRequestViewModel : BindableObject
    {
        private readonly LeaveRequestService service;
        private readonly UserContextService userContextService;
        private readonly List<Absence> holidayTypes;
        private readonly List<Absence> absenceTypes;
        private string? category, duration;

        public LeaveRequestViewModel(LeaveRequestService service, UserContextService userContextService)
        {
            this.service = service;
            this.userContextService = userContextService;

            // Types and settings come from the login details.
            var user = userContextService.loggedInUser;
            holidayTypes = user?.HolidayTypes ?? new();
            absenceTypes = user?.AbsenceRequestedTypes ?? new();
            Durations = user?.HideCustomHolidays == true
                ? new() { "Full day", "1st half", "2nd half" }
                : new() { "Full day", "1st half", "2nd half", "Custom" };
            UpdateTypes();

            ShowRingsCommand = new Command(() => { IsRingView = true; Refresh(); });
            ShowTableCommand = new Command(() => { IsRingView = false; Refresh(); });
            RefreshCommand = new Command(async () =>
            {
                try { await LoadAsync(); }
                finally { IsRefreshing = false; }
            });
            OpenRequestCommand = new Command(OpenRequestSheet);
            SendCommand = new Command(async () => await SendAsync());
            RemoveCommand = new Command(async () => await RemoveAsync());
            CloseCommand = new Command(CloseSheets);
            SelectCategoryCommand = new Command<string>(c => SelectedCategory = c);
            SelectDurationCommand = new Command<string>(d => SelectedDuration = d);
        }

        public ICommand ShowRingsCommand { get; }
        public ICommand ShowTableCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand OpenRequestCommand { get; }
        public ICommand SendCommand { get; }
        public ICommand RemoveCommand { get; }
        public ICommand CloseCommand { get; }
        public ICommand SelectCategoryCommand { get; }
        public ICommand SelectDurationCommand { get; }

        // Entitlements
        public bool IsRingView { get; private set; } = true;
        public bool IsTableView => !IsRingView;
        public double HolidayMax { get; private set; }
        public double HolidayBooked { get; private set; }
        public string HolidayText { get; private set; } = "";
        public double SickMax { get; private set; }
        public double SickBooked { get; private set; }
        public string SickText { get; private set; } = "";
        public double AbsenceMax { get; private set; }
        public double AbsenceBooked { get; private set; }
        public string AbsenceText { get; private set; } = "";
        public List<EntitlementRow> EntitlementRows { get; private set; } = new();
        public double HolidayProgress => Ratio(HolidayBooked, HolidayMax);
        public double SickProgress => Ratio(SickBooked, SickMax);
        public double AbsenceProgress => Ratio(AbsenceBooked, AbsenceMax);

        // Requests
        public List<AbsenteeRecord> RequestedHolidays { get; private set; } = new();
        public AbsenteeRecord? SelectedRequest { get; private set; }
        public bool CanRemove => SelectedRequest != null
            && SelectedRequest.AbsenceDate > DateTime.Now.Date
            && !(SelectedRequest.AbsenceName ?? "").ToLower().Contains("bank holiday");
        public string ManageText => CanRemove
            ? "Removing a request can't be undone."
            : "This request can't be removed.";

        // Screen state
        public bool IsBusy { get; private set; }
        public bool IsSuccess { get; private set; }
        // Set by the pull-to-refresh control.
        private bool isRefreshing;
        public bool IsRefreshing
        {
            get => isRefreshing;
            set
            {
                isRefreshing = value;
                OnPropertyChanged(nameof(IsRefreshing));
                OnPropertyChanged(nameof(ShowLoader));
            }
        }
        // No centre loader while the pull spinner is showing.
        public bool ShowLoader => IsBusy && !IsRefreshing;
        public bool IsRequestSheetOpen { get; private set; }
        public bool IsManageSheetOpen { get; private set; }
        public bool IsSheetOpen => IsRequestSheetOpen || IsManageSheetOpen;
        public bool HasAbsenceTypes => absenceTypes.Count > 0;
        public string PageTitle => HasAbsenceTypes ? "Holiday/Absence" : "Holidays";
        public string RequestButtonText => HasAbsenceTypes ? "Request holiday/absence" : "Request holiday";
        public string StatusTitle => HasAbsenceTypes ? "Holiday/Absence status" : "Holiday status";

        // Request form
        public List<string> Categories { get; } = new() { "Holiday", "Absence" };
        public List<string> Durations { get; }
        // Keep the same list until the category changes, or the picker clears its selection.
        public List<string> Types { get; private set; } = new();
        public bool ShowTypes => !HasAbsenceTypes || category != null;
        public bool IsCustom => duration == "Custom";
        public bool IsNotCustom => !IsCustom;
        public DateTime Today => DateTime.Today;
        public string? SelectedType { get; set; }
        public bool ShowCustomDuration => Durations.Contains("Custom");

        private DateTime startDate = DateTime.Today, endDate = DateTime.Today;
        private DateTime customStartDate = DateTime.Today, customEndDate = DateTime.Today;
        private TimeSpan customStartTime = new(9, 0, 0), customEndTime = new(13, 0, 0);

        // Moving the start date past the end date also moves the end date.
        public DateTime StartDate
        {
            get => startDate;
            set
            {
                startDate = value;
                if (endDate < value) { endDate = value; OnPropertyChanged(nameof(EndDate)); }
                OnPropertyChanged(nameof(RequestSummary));
            }
        }
        public DateTime EndDate
        {
            get => endDate;
            set { endDate = value; OnPropertyChanged(nameof(RequestSummary)); }
        }
        public DateTime CustomStartDate
        {
            get => customStartDate;
            set
            {
                customStartDate = value;
                if (customEndDate < value) { customEndDate = value; OnPropertyChanged(nameof(CustomEndDate)); }
                OnPropertyChanged(nameof(RequestSummary));
            }
        }
        public DateTime CustomEndDate
        {
            get => customEndDate;
            set { customEndDate = value; OnPropertyChanged(nameof(RequestSummary)); }
        }
        public TimeSpan CustomStartTime
        {
            get => customStartTime;
            set { customStartTime = value; OnPropertyChanged(nameof(RequestSummary)); }
        }
        public TimeSpan CustomEndTime
        {
            get => customEndTime;
            set { customEndTime = value; OnPropertyChanged(nameof(RequestSummary)); }
        }

        // For example "3 days · Mon 28 Dec – Wed 30 Dec".
        public string RequestSummary
        {
            get
            {
                var first = IsCustom ? CustomStartDate : StartDate;
                var last = IsCustom ? CustomEndDate : EndDate;
                var count = (last.Date - first.Date).Days + 1;
                var days = duration is "1st half" or "2nd half" ? count * 0.5 : count;
                var range = count == 1 ? $"{first:ddd d MMM}" : $"{first:ddd d MMM} – {last:ddd d MMM}";
                var time = IsCustom ? $" · {CustomStartTime:hh\\:mm}–{CustomEndTime:hh\\:mm} daily" : "";
                return IsCustom
                    ? $"{count} {(count == 1 ? "day" : "days")} · {range}{time}"
                    : $"{days:0.#} {(days == 1 ? "day" : "days")} · {range}";
            }
        }

        public string? SelectedCategory
        {
            get => category;
            set
            {
                if (category == value) return;
                category = value;
                SelectedType = null;
                UpdateTypes();
                Refresh();
            }
        }

        public string? SelectedDuration
        {
            get => duration;
            set
            {
                if (duration == value) return;
                duration = value;
                OnPropertyChanged(nameof(SelectedDuration));
                OnPropertyChanged(nameof(IsCustom));
                OnPropertyChanged(nameof(IsNotCustom));
                OnPropertyChanged(nameof(RequestSummary));
            }
        }

        public async Task LoadAsync()
        {
            await RunAsync(async () =>
            {
                var entitlements = await service.GetEntitlementsAsync(CreateRequest());
                var details = await service.GetEntitlementDetailsAsync(CreateRequest());

                var first = entitlements?.Entitlements?.FirstOrDefault();
                if (first != null)
                {
                    HolidayMax = D(first.HolidayEntitlement);
                    HolidayBooked = D(first.HolidayBooked);
                    HolidayText = Summary(first.HolidayBooked, first.HolidayRemaining);
                    SickMax = D(first.SickEntitlement);
                    SickBooked = D(first.SickBooked);
                    SickText = Summary(first.SickBooked, first.SickRemaining);
                    AbsenceMax = D(first.AbsenceEntitlement);
                    AbsenceBooked = D(first.AbsenceBooked);
                    AbsenceText = Summary(first.AbsenceBooked, first.AbsenceRemaining);
                    EntitlementRows = BuildRows(details?.EntitlementDetails);
                }

                RequestedHolidays = entitlements?.RequestedHolidays ?? new();
            });
        }

        public void SelectRequest(AbsenteeRecord request)
        {
            if (IsBusy) return;
            SelectedRequest = request;
            IsManageSheetOpen = true;
            Refresh();
        }

        public void CloseSheets()
        {
            IsRequestSheetOpen = IsManageSheetOpen = false;
            Refresh();
        }

        private void OpenRequestSheet()
        {
            category = HasAbsenceTypes ? "Holiday" : null;
            duration = "Full day";
            SelectedType = null;
            UpdateTypes();
            startDate = endDate = customStartDate = customEndDate = DateTime.Today;
            IsRequestSheetOpen = true;
            Refresh();
        }

        private async Task SendAsync()
        {
            var custom = IsCustom;
            var start = custom ? CustomStartDate.Date + CustomStartTime : StartDate.Date;
            var end = custom ? CustomEndDate.Date + CustomEndTime : EndDate.Date;

            var problem =
                HasAbsenceTypes && category == null ? "Choose a category." :
                Types.Count == 0 ? "No leave types are available." :
                SelectedType == null ? "Choose a type." :
                duration == null ? "Choose a duration." :
                custom && start == end ? "Time must be set correctly." :
                end < start ? "The end must be after the start." : null;

            if (problem != null)
            {
                await ToastView.ShowErrorAsync("Time Error", problem);
                return;
            }

            var isAbsence = category == "Absence";
            var absenceId = (isAbsence ? absenceTypes : holidayTypes).First(t => t.Name == SelectedType).Id;
            var durationIndex = Durations.IndexOf(duration!);

            var records = new List<AbsenteeRecord>();
            var days = (end.Date - start.Date).Days;
            for (var i = 0; i <= days; i++)
            {
                records.Add(CreateRecord(absenceId, durationIndex, start.AddDays(i), end.TimeOfDay));
            }

            MobileAppActionResponse? response = null;
            var sent = await RunAsync(async () =>
            {
                var request = CreateRequest();
                request.absenteeRecords = records;
                response = await service.SendRequestAsync(request);
            });
            if (!sent) return;

            if (response != null && response.HolidayRequestresponsestatus != "OK")
            {
                await ToastView.ShowErrorAsync(isAbsence ? "Absence request rejected" : "Holiday request rejected",
                    FriendlyError(response.HolidayRequestresponsestatus));
                return;
            }

            IsRequestSheetOpen = false;
            await LoadAsync();
            await ShowSuccessAsync();
        }

        private async Task RemoveAsync()
        {
            var request = SelectedRequest;
            if (request == null || !CanRemove || IsBusy) return;

            IsManageSheetOpen = false;
            Refresh();

            var removed = await ConfirmationView.ShowAsync(new PopupOptions
            {
                Tone = PopupTone.Danger,
                Icon = FontAwesomeSolid.TrashCan,
                Title = "Remove request?",
                Message = $"{request.AbsenceName} on {request.AbsenceDateDisplay}. This can't be undone.",
                PrimaryText = "Remove",
                PrimaryIcon = FontAwesomeSolid.TrashCan,
                SecondaryText = "Keep",

                OnPrimary = async () =>
                {
                    MobileAppActionResponse? response = null;
                    var done = await RunAsync(async () =>
                    {
                        var action = CreateRequest();
                        action.absenteeRecords = new List<AbsenteeRecord> { request };
                        response = await service.DeleteRequestAsync(action);
                    });

                    if (!done) throw new InvalidOperationException("Remove request failed.");

                    if (response?.IsAbsenteeRecordDeleted != true)
                    {
                        _ = ToastView.ShowErrorAsync("Holidays", "The request couldn't be removed.");
                        throw new InvalidOperationException("Request was not deleted.");
                    }
                }
            });

            if (!removed) return;

            await LoadAsync();
            await ShowSuccessAsync();
        }

        private AbsenteeRecord CreateRecord(int absenceId, int durationIndex, DateTime day, TimeSpan endTime)
        {
            var request = CreateRequest();
            var userId = (int?)request.UserId ?? 0;

            var record = new AbsenteeRecord
            {
                EmployeeId = (int?)request.EmployeeId ?? 0,
                AbsenceDate = day.Date,
                AbsenceId = absenceId,
                Status = 10,
                CompanyId = (int?)request.CompanyId ?? 0,
                UpdatedByUserId = userId,
                UpdatedDate = DateTime.Now,
                CreatedByUserId = userId,
                CreatedDate = DateTime.Now
            };

            switch (durationIndex)
            {
                case 0: record.DurationInDays = 1; record.Duration = DurationType.FullDay; break;
                case 1: record.DurationInDays = 0.5M; record.Duration = DurationType.FirstHalf; break;
                case 2: record.DurationInDays = 0.5M; record.Duration = DurationType.SecondHalf; break;
                default:
                    record.DurationInDays = 0;
                    record.Duration = DurationType.Custom;
                    record.Start = day;
                    record.Finish = day.Date + endTime;
                    break;
            }
            return record;
        }

        private static string FriendlyError(string? code) => code switch
        {
            "EXCEEDED_TWO_ABSENCES" => "Can only have two absences against a day.",
            "MULTIPLE_ABSENCE_DAYS" => "Multiple absence days on the same day not allowed.",
            "HOLIDAY_BLACKOUT" => "Holiday refused due to a request within a blackout period.",
            "THRESHOLD_EXCEEDED" => "Tag threshold exceeded.",
            "LOCKED" => "Day is currently locked.",
            "ENTITLEMENT_EXCEEDED" => "Employee entitlement reached.",
            "SSP_RULES_VIOLATED" => "SSP rules violated.",
            _ => "A problem occurred requesting your holiday, please try again later."
        };

        // Holiday types 1 to 10 are separate properties on the entitlement details.
        private List<EntitlementRow> BuildRows(object? details)
        {
            var rows = new List<EntitlementRow>();
            if (details == null) return rows;

            object? Get(string name) => details.GetType().GetProperty(name)?.GetValue(details);

            var numbers = userContextService.loggedInUser?.CompanyId == 610 ? Enumerable.Range(4, 5) : Enumerable.Range(1, 10);
            foreach (var i in numbers)
            {
                if (Get($"HolidayType{i}") is not string type) continue;
                var taken = D(Get($"HolidayTaken{i}"));
                var left = D(Get($"HolidayEntitlement{i}")) + D(Get($"HolidayCarried{i}")) - taken;
                rows.Add(new EntitlementRow { Type = type, Booked = taken.ToString("0.##"), Remaining = left.ToString("0.##") });
            }
            return rows;
        }

        private MobileAppAction CreateRequest()
        {
            var user = userContextService.loggedInUser
                ?? throw new InvalidOperationException("User session not found.");

            return new MobileAppAction
            {
                ClockingInfo = new ClockingInfo { EmployeeId = user.EmployeeId ?? 0 },
                EmployeeId = user.EmployeeId ?? 0,
                UserId = user.UserId,
                CompanyId = user.CompanyId,
                MobileAppAccess = user.MobileAppAccess
            };
        }

        private void UpdateTypes() =>
            Types = (category == "Absence" ? absenceTypes : holidayTypes).Select(t => t.Name).ToList();

        private static double Ratio(double booked, double max) => max <= 0 ? 0 : Math.Min(1, booked / max);
        private static double D(object? value) => value == null ? 0 : Convert.ToDouble(value);
        private static string Summary(object? booked, object? remaining) => $"{D(booked):0.##} booked · {D(remaining):0.##} left";

        private async Task ShowSuccessAsync()
        {
            IsSuccess = true;
            Refresh();
            await Task.Delay(2000);
            IsSuccess = false;
            Refresh();
        }

        private async Task<bool> RunAsync(Func<Task> work)
        {
            if (IsBusy) return false;
            IsBusy = true;
            Refresh();
            try
            {
                await work();
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                await ToastView.ShowErrorAsync("Holidays", $"{ex.GetType().Name}: {ex.Message}");
                return false;
            }
            finally
            {
                IsBusy = false;
                Refresh();
            }
        }

        // Updates everything on screen.
        private void Refresh() => OnPropertyChanged(string.Empty);
    }
}