namespace ClockNestsApp.MVVM.Models.MobileAppModels
{
    public class MobileAppHomeScreen
    {
        public decimal HolidayEntitlement { get; set; }
        public decimal HolidayBooked { get; set; }
        public decimal SickEntitlement { get; set; }
        public decimal SickBooked { get; set; }
        public decimal AbsenceEntitlement { get; set; }
        public decimal AbsenceBooked { get; set; }
        public bool IsClockedIn { get; set; }
    }
}
