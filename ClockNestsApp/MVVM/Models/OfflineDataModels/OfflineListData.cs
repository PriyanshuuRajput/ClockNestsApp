using System;
using System.Collections.Generic;
using System.Text;

namespace ClockNestsApp.MVVM.Models.OfflineDataModels
{
    public class OfflineListData
    {
        public DateTime ClockingTime { get; set; }
        public string ClockingTimeDisplay => ClockingTime.ToString("dd/MM/yyyy HH:mm:ss");
        public string? ClockingTypeName { get; set; }
    }
}
