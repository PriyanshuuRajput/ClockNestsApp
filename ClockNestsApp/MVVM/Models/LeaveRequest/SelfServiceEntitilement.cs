namespace ClockNestsApp.MVVM.Models.LeaveRequest
{
    public class SelfServiceEntitilement
    {
        public string HolidayType { get; set; }
        public decimal HolidayEntitlement { get; set; }
        public decimal HolidayBooked { get; set; }
        public decimal HolidayRemaining { get; set; }
        public decimal SickEntitlement { get; set; }
        public decimal SickBooked { get; set; }
        public decimal SickRemaining { get; set; }
        public decimal AbsenceEntitlement { get; set; }
        public decimal AbsenceBooked { get; set; }
        public decimal AbsenceRemaining { get; set; }
    }
}
