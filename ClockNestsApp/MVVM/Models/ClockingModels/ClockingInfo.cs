using ClockNestsApp.MVVM.Models.Enums;

namespace ClockNestsApp.MVVM.Models.ClockingModels
{
    public class ClockingInfo
    {
        public int EmployeeId { get; set; }
        public DateTime? ClockingTime { get; set; }
        public ClockingType ClockingType { get; set; }
        public int TerminalCode { get; set; }
        public int ChangeId { get; set; }
        public decimal? Longitude { get; set; }
        public decimal? Latitude { get; set; }
        public ClockingDevice ClockingDevice { get; set; }
    }
}
