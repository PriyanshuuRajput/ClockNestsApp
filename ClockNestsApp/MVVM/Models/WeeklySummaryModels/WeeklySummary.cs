using ClockNestsApp.Common;
using ClockNestsApp.MVVM.Models.WorkRecordNoteModels;

namespace ClockNestsApp.MVVM.Models.WeeklySummaryModels
{
    public class WeeklySummary
    {
        public int? EmployeeId { get; set; }
        public DateTime? ShiftDate { get; set; }
        public int? RosterShiftId { get; set; }
        public string RosterShiftCode { get; set; }
        public int? ScheduledShiftId { get; set; }
        public string ScheduledShiftCode { get; set; }
        public int? EmployeeShiftId { get; set; }
        public int? ShiftId { get; set; }
        public string ShiftCode { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public int? TotalMins { get; set; }
        public int? ContractedMins { get; set; }
        public int? OvertimeMins { get; set; }
        public bool? IsLate { get; set; }
        public bool? IsVerified { get; set; }
        public bool? IsLocked { get; set; }
        public string DisplayLocked { get; }
        public string DisplayVerified { get; }
        public int? AbsenceTypeId { get; set; }
        public string Status { get; set; }
        public int? ShiftStartTime { get; set; }
        public int? ShiftEndTime { get; set; }
        public int? RosterStartTime { get; set; }
        public int? RosterEndTime { get; set; }
        public int StatusId { get; set; }
        public bool VerifyDisabled { get; set; }
        public string Day => ShiftDate?.DayOfWeek.ToString() ?? string.Empty;
        public double Hours => Math.Round(TimeSpan.FromMinutes(TotalMins.GetValueOrDefault(0)).TotalHours, 2);
        public double Contracted => Math.Round(TimeSpan.FromMinutes(ContractedMins.GetValueOrDefault(0)).TotalHours, 2);

        public string HoursDisplay
        {
            get
            {
                return Helper.GetHoursMinsString(TotalMins == null ? 0 : (int)TotalMins);
            }
        }

        public string ContractedDisplay
        {
            get
            {
                return Helper.GetHoursMinsString(ContractedMins == null ? 0 : (int)ContractedMins);
            }
        }

        public string VarianceDisplay
        {
            get
            {
                string varianceDisplay = string.Empty;

                int variance = (TotalMins == null ? 0 : (int)TotalMins) - (ContractedMins == null ? 0 : (int)ContractedMins);

                if (variance > 0)
                    varianceDisplay = "+";

                return varianceDisplay += Helper.GetHoursMinsString(variance);
            }
        }

        public string OvertimeDisplay
        {
            get
            {
                return Helper.GetHoursMinsString(OvertimeMins == null ? 0 : (int)OvertimeMins);
            }
        }

        public string StartDateDisplay => ShiftDate?.ToString("d") ?? string.Empty;
        public string StartTimeDisplay => StartTime?.ToString("HH:mm") ?? string.Empty;
        public string EndTimeDisplay => EndTime?.ToString("HH:mm") ?? string.Empty;
        public bool IsAvailableForShift { get; set; }
        public List<WorkRecordNote> WorkRecordNotes { get; set; }

        public int HolidayThresholdForCurrentDay { get; set; }
        public int HolidaysTakenForCurrentDay { get; set; }

        public string HolidayThresholdDetailsDisplay
        {
            get
            {
                var holidayThresholdDetailsDisplay = (HolidayThresholdForCurrentDay - HolidaysTakenForCurrentDay) + " day(s) out of " + HolidayThresholdForCurrentDay + " available";

                holidayThresholdDetailsDisplay = IsHolidayThresholdAvailable ? holidayThresholdDetailsDisplay : "n/a";

                return (Day == string.Empty || Day.Equals("Total")) ? string.Empty : holidayThresholdDetailsDisplay;
            }
        }

        public bool IsHolidayThresholdAvailable { get; set; }
    }
}
