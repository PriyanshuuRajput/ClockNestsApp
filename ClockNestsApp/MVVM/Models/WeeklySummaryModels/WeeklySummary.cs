using ClockNestsApp.Common;
using ClockNestsApp.MVVM.Models.WorkRecordNoteModels;

namespace ClockNestsApp.MVVM.Models.WeeklySummaryModels
{
    public class WeeklySummary
    {
        public int? EmployeeId { get; set; }
        public DateTime? ShiftDate { get; set; }
        public int? RosterShiftId { get; set; }
        public string? RosterShiftCode { get; set; }
        public int? ScheduledShiftId { get; set; }
        public string? ScheduledShiftCode { get; set; }
        public int? EmployeeShiftId { get; set; }
        public int? ShiftId { get; set; }
        public string? ShiftCode { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public int? TotalMins { get; set; }
        public int? ContractedMins { get; set; }
        public int? OvertimeMins { get; set; }
        public int? AbsenceTypeId { get; set; }
        public int? ShiftEndTime { get; set; }
        public bool? IsLate { get; set; }
        public double Hours => Math.Round(TimeSpan.FromMinutes(TotalMins.GetValueOrDefault(0)).TotalHours, 2);
        public double Contracted => Math.Round(TimeSpan.FromMinutes(ContractedMins.GetValueOrDefault(0)).TotalHours, 2);

        public string StartDateDisplay => ShiftDate?.GetRegionFormat() ?? string.Empty;

        public string Day
        {
            get
            {
                if (ShiftDate == null)
                {
                    return "Total";
                }
                else if (ShiftDate.Value.Date.Equals(DateTime.Now.Date))
                {
                    return "★ " + ShiftDate.Value.DayOfWeek;
                }
                else
                {

                    return ShiftDate.Value.DayOfWeek.ToString();
                }

            }
        }

        public string RosterShiftCodeDisplay
        {
            get
            {
                var rosterShiftDisplay = "Roster: " + RosterShiftCode;

                return (Day == string.Empty || Day.Equals("Total")) ? string.Empty : rosterShiftDisplay;
            }
        }

        public string ShiftCodeDisplay
        {
            get
            {
                return "Actual shift: " + ShiftCode;
            }
        }

        public string StartTimeDisplay
        {
            get
            {
                var startTimeDisplay = "Start time: " + StartTime?.ToString("HH:mm") ?? string.Empty;

                return (Day == string.Empty || Day.Equals("Total")) ? string.Empty : startTimeDisplay;
            }

        }
        public string EndTimeDisplay
        {
            get
            {
                var endTimeDisplay = "End time: " + EndTime?.ToString("HH:mm") ?? string.Empty;

                return (Day == string.Empty || Day.Equals("Total")) ? string.Empty : endTimeDisplay;
            }

        }

        public string HoursDisplay
        {
            get
            {
                return "Hours: " + Helper.GetHoursMinsString(TotalMins == null ? 0 : (int)TotalMins);
            }

        }

        public string ContractedDisplay
        {
            get
            {
                return "Contracted: " + Helper.GetHoursMinsString(ContractedMins == null ? 0 : (int)ContractedMins);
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

                varianceDisplay += Helper.GetHoursMinsString(variance);

                return "Variance: " + varianceDisplay;
            }

        }

        public string BgColor
        {
            get
            {
                if (Day == string.Empty || Day.Equals("Total"))
                    return "white";

                if (AbsenceTypeId != null)
                {
                    if (AbsenceTypeId == 1)
                    {
                        return "yellow";
                    }
                    else if (AbsenceTypeId == 2)
                    {
                        return "cyan";
                    }
                    else if (AbsenceTypeId == 3)
                    {
                        return "magenta";
                    }
                    else if (AbsenceTypeId == 4)
                    {
                        return "orange";
                    }
                    else if (AbsenceTypeId == 5)
                    {
                        return "coral";
                    }
                }

                if (IsLate != null && IsLate.Value)
                {
                    return "red";
                }
                else if (EmployeeShiftId != null && EmployeeShiftId != 0)
                {
                    return "#33cc33";
                }
                else if (Contracted == 00 || Contracted == 0)
                {
                    return "white";
                }
                else if (RosterShiftCode != "" || RosterShiftCode != "-" || ScheduledShiftCode != "" || ScheduledShiftCode != "-")
                {
                    return "#90ee90";
                }

                return "white";
            }
        }

        public bool NonBoldText
        {
            get
            {
                return (Day == string.Empty || Day.Equals("Total")) ? false : true;
            }
        }

        public bool BoldText
        {
            get
            {
                return (Day == string.Empty || Day.Equals("Total")) ? true : false;
            }
        }

        public List<WorkRecordNote>? WorkRecordNotes { get; set; }
        public bool IsAvailableForShift { get; set; }

        public int HolidayThresholdForCurrentDay { get; set; }

        public int HolidaysTakenForCurrentDay { get; set; }

        public string HolidayThresholdDetailsDisplay
        {
            get
            {
                var holidayThresholdDetailsDisplay = "Holiday slot: " + (HolidayThresholdForCurrentDay - HolidaysTakenForCurrentDay) + " day(s) out of " + HolidayThresholdForCurrentDay + " available";

                holidayThresholdDetailsDisplay = IsHolidayThresholdAvailable ? holidayThresholdDetailsDisplay : "Holiday slot: n/a";

                return (Day == string.Empty || Day.Equals("Total")) ? string.Empty : holidayThresholdDetailsDisplay;
            }

        }
        public bool IsHolidayThresholdAvailable { get; set; }
    }

}