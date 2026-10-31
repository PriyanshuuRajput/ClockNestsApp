using System;
using System.Collections.Generic;
using System.Text;

namespace ClockNestsApp.MVVM.Models.EmployeeModels
{
    public class EmployeePhoto
    {
        public int EmployeeId { get; set; }

        public byte[] Photo { get; set; } = null!;

        public virtual Employee Employee { get; set; } = null!;
    }
}
