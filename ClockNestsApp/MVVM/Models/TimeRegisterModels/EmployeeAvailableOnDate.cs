namespace ClockNestsApp.MVVM.Models.TimeRegisterModels
{
    public class EmployeeAvailableOnDate
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public int CompanyId { get; set; }
        public DateTime AvailableDate { get; set; }
        public int CreatedByUserId { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsAvailable { get; set; }
    }
}
