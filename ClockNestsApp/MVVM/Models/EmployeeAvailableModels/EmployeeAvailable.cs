using ClockNestsApp.MVVM.Models.EmployeeModels;

namespace ClockNestsApp.MVVM.Models.EmployeeAvailable
{
    public class EmployeeAvailable
    {
        public int Id { get; set; }

        public int EmployeeId { get; set; }

        public int CompanyId { get; set; }

        public DateTime AvailableDate { get; set; }

        public bool IsAvailable { get; set; }

        public int CreatedByUserId { get; set; }

        public DateTime CreatedDate { get; set; }

       // public virtual Company Company { get; set; } = null!;

        public virtual User CreatedByUser { get; set; } = null!;

        public virtual Employee Employee { get; set; } = null!;
    }
}
