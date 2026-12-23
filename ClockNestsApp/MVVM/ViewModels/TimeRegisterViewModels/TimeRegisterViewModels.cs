using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models.AbsenteeRecordModels;
using ClockNestsApp.MVVM.Models.ClockingModels;
using ClockNestsApp.MVVM.Models.Holiday;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.Models.TimeRegisterModels;
using ClockNestsApp.MVVM.Models.WeeklySummaryModels;
using ClockNestsApp.Services.Shared;
using ClockNestsApp.Services.TimeRegister;
using System.Text.Json;
using System.Windows.Input;

namespace ClockNestsApp.MVVM.ViewModels.TimeRegisterViewModels
{
    public class TimeRegisterViewModels : BindableObject
    {
        private readonly TimeRegisterService service;
        private readonly UserContextService userContextService;
        private int weekOffset;
        private string? category;
        private WeeklySummary? weekTotal;

        public TimeRegisterViewModels(TimeRegisterService service , UserContextService userContextService)
        {
            this.service = service;
            this.userContextService = userContextService;
            PreviousWeekCommand = new Command(async () => await LoadWeekAsync(weekOffset - 1));
            NextWeekCommand = new Command(async () => await LoadWeekAsync(weekOffset + 1));
            ThisWeekCommand = new Command(async () => await LoadWeekAsync(0));
            EditCommand = new Command(() => { if (!IsBusy && Days.Count > 0) { IsEditing = true; Refresh(); } });
            CancelCommand = new Command(async () => await CancelAsync());
            SaveCommand = new Command(async () => await SaveAsync());
            BookCommand = new Command(OpenHolidayForm);
            CloseCommand = new Command(CloseSheets);
            SendCommand = new Command(Send);
        }

        public ICommand PreviousWeekCommand { get; }
        public ICommand NextWeekCommand { get; }
        public ICommand ThisWeekCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand BookCommand { get; }
        public ICommand CloseCommand { get; }
        public ICommand SendCommand { get; }

        // Week
        public List<WeeklySummary> Days { get; private set; } = new();
        public string TodayText => DateTime.Today.ToString("dddd, d MMMM");
        public string WeekText => Days.Count == 0 ? "" : $"{Days[0].ShiftDate:d MMM} – {Days[^1].ShiftDate:d MMM}";
        public string TotalText => weekTotal?.HoursDisplay ?? "—";
        public string ContractedText => weekTotal?.ContractedDisplay ?? "";
        public bool CanEdit => weekOffset >= 0;
        public bool IsBusy { get; private set; }

        public bool IsEditing { get; private set; }
        public bool IsViewing => !IsEditing;
        public WeeklySummary? SelectedDay { get; private set; }
        public bool IsDaySheetOpen { get; private set; }
        public bool IsHolidaySheetOpen { get; private set; }
        public bool IsSheetOpen => IsDaySheetOpen || IsHolidaySheetOpen;

        public List<string> Categories { get; } = new() { "Holiday", "Absence" };
        public List<string> Durations { get; } = Preferences.Get("hideCustomHolidays", false)
            ? new() { "Full day", "1st half", "2nd half" }
            : new() { "Full day", "1st half", "2nd half", "Custom" };
        private readonly List<string> holidayTypes = ReadTypes("holidaytypes");
        private readonly List<string> absenceTypes = ReadTypes("absencerequestedtypes");
        public List<string> Types => category == "Absence" ? absenceTypes : holidayTypes;
        public bool HasCategories => absenceTypes.Count > 0;
        public bool ShowTypes => !HasCategories || category != null;
        public string? SelectedCategory
        {
            get => category;
            set
            {
                if (category == value) return;
                category = value;
                SelectedType = null;
                Refresh();
            }
        }
        public string? SelectedType { get; set; }
        private string? duration;
        public string? SelectedDuration
        {
            get => duration;
            set { duration = value; OnPropertyChanged(nameof(IsCustom)); }
        }
        public bool IsCustom => duration == "Custom";
        public TimeSpan StartTime { get; set; } = new(9, 0, 0);
        public TimeSpan EndTime { get; set; } = new(13, 0, 0);

        public async Task LoadWeekAsync(int offset = 0)
        {
            await RunAsync(async () =>
            {
                var request = CreateRequest();
                request.TimesheetWeekIncrement = offset;
                var data = await service.GetTimesheetAsync(request);

                if (data?.WeeklySummary == null)
                {
                    await ToastView.ShowErrorAsync("Couldn't load this week. Please try again.");
                    return;
                }

                if (data.HasAccessChanged)
                {
                    await ToastView.ShowErrorAsync("Your access has changed. Please log in again.");
                    return;
                }

                var days = data.WeeklySummary.ToList();

                weekTotal = days.Count > 7 ? days[7] : null;
                if (days.Count > 7) days.RemoveAt(7);

                var threshold = data.HolidayThreshold;
                if (threshold != null && threshold.Id > 0)
                {
                    foreach (var day in days.Where(d => d.ShiftDate.HasValue))
                    {
                        day.IsHolidayThresholdAvailable = true;
                        switch (day.ShiftDate!.Value.DayOfWeek)
                        {
                            case DayOfWeek.Monday: day.HolidayThresholdForCurrentDay = threshold.HolidayMonday; break;
                            case DayOfWeek.Tuesday: day.HolidayThresholdForCurrentDay = threshold.HolidayTuesday; break;
                            case DayOfWeek.Wednesday: day.HolidayThresholdForCurrentDay = threshold.HolidayWednesday; break;
                            case DayOfWeek.Thursday: day.HolidayThresholdForCurrentDay = threshold.HolidayThursday; break;
                            case DayOfWeek.Friday: day.HolidayThresholdForCurrentDay = threshold.HolidayFriday; break;
                            case DayOfWeek.Saturday: day.HolidayThresholdForCurrentDay = threshold.HolidaySaturday; break;
                            case DayOfWeek.Sunday: day.HolidayThresholdForCurrentDay = threshold.HolidaySunday; break;
                        }

                        int taken = 0;
                        foreach (var holiday in data.RequestedHolidays)
                        {
                            if (holiday.AbsenceDate == day.ShiftDate) taken++;
                        }
                        day.HolidaysTakenForCurrentDay = taken;
                    }
                }

                Days = days;
                weekOffset = offset;
            });
        }

        public void SelectDay(WeeklySummary day)
        {
            if (IsBusy) return;
            SelectedDay = day;
            IsDaySheetOpen = true;
            Refresh();
        }

        public void CloseSheets()
        {
            IsDaySheetOpen = IsHolidaySheetOpen = false;
            Refresh();
        }

        private async Task CancelAsync()
        {
            if (IsBusy) return;
            IsEditing = false;
            await LoadWeekAsync(weekOffset); 
        }

        private async Task SaveAsync()
        {
            var saved = false;

            await RunAsync(async () =>
            {
                var companyId = Preferences.Get("companyid", 0);
                var userId = Preferences.Get("userid", 0);

                var availability = Days
                    .Where(d => d.ShiftDate.HasValue && d.EmployeeId.HasValue)
                    .Select(d => new EmployeeAvailableOnDate
                    {
                        AvailableDate = d.ShiftDate!.Value,
                        EmployeeId = d.EmployeeId!.Value,
                        CompanyId = companyId,
                        IsAvailable = d.IsAvailableForShift,
                        CreatedDate = DateTime.Now,
                        CreatedByUserId = userId
                    })
                    .ToList();

                var request = CreateRequest();
                request.EmployeeAvailableOnDates = availability;
                var response = await service.SetShiftAvailabilityAsync(request);
                saved = response != null && response.IsEmployeeAvailableOnDateSaved;
            });

            if (!saved)
            {
                await ToastView.ShowErrorAsync("Your availability wasn't saved. Please try again.");
                return;
            }

            IsEditing = false;
            await LoadWeekAsync(weekOffset);
            await ToastView.ShowSuccessAsync("Availability saved.");
        }

        private void OpenHolidayForm()
        {
            category = SelectedType = duration = null;
            IsDaySheetOpen = false;
            IsHolidaySheetOpen = true;
            Refresh();
        }

        private async void Send()
        {
            var problem =
                HasCategories && category == null ? "Choose a category." :
                SelectedType == null ? "Choose a type." :
                duration == null ? "Choose a duration." :
                IsCustom && EndTime <= StartTime ? "End time must be after start time." : null;

            if (problem != null)
            {
                await ToastView.ShowErrorAsync(problem);
                return;
            }
            CloseSheets();
            await ToastView.ShowInfoAsync("Sending requests isn't connected yet. Nothing was sent.");
        }

        private MobileAppAction CreateRequest()
        {
            var user = userContextService.loggedInUser ?? throw new InvalidOperationException("User session not found.");

            return new MobileAppAction
            {
                ClockingInfo = new ClockingInfo
                {
                    EmployeeId = user.EmployeeId ?? 0
                },
                EmployeeId = user.EmployeeId ?? 0,
                UserId = user.UserId,
                CompanyId = user.CompanyId,
                MobileAppAccess = user.MobileAppAccess
            };
        }

        private static List<string> ReadTypes(string key)
        {
            var json = Preferences.Get(key, "[]");
            var types = JsonSerializer.Deserialize<List<Absence>>(json);
            return types?.Select(t => t.Name).ToList() ?? new();
        }

        private async Task RunAsync(Func<Task> work)
        {
            if (IsBusy) return;
            IsBusy = true;
            Refresh();
            try
            {
                await work();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                await ToastView.ShowErrorAsync("Something went wrong. Check your connection and try again.");
            }
            finally
            {
                IsBusy = false;
                Refresh();
            }
        }
        public void OpenHolidaySheet(WeeklySummary day)
        {
            if (IsBusy) return;
            SelectedDay = day;
            category = SelectedType = duration = null;  
            IsDaySheetOpen = false;
            IsHolidaySheetOpen = true;
            Refresh();
        }

        public async Task GoToDateAsync(DateTime date)
        {
            var offset = (int)Math.Floor((date.Date - DateTime.Today).TotalDays / 7.0);
            await LoadWeekAsync(offset);
        }
        private static DateTime StartOfWeek(DateTime d)
        {
            var diff = (7 + (int)d.DayOfWeek - (int)DayOfWeek.Monday) % 7;
            return d.Date.AddDays(-diff);
        }

        private void Refresh() => OnPropertyChanged(string.Empty);
    }
}