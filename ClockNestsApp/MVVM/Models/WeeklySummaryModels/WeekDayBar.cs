namespace ClockNestsApp.MVVM.Models.WeeklySummaryModels
{
    public class WeekDayBar
    {
        public string Day { get; set; } = "";
        public string HoursText { get; set; } = "";
        public double BarHeight { get; set; }
        public Color BarColor { get; set; } = Colors.Transparent;
        public Color DayColor { get; set; } = Colors.Gray;
        public FontAttributes DayFont { get; set; } = FontAttributes.None;
        public double OvertimeHeight { get; set; }    
        public double GhostHeight { get; set; }       
        public bool IsGhost { get; set; }
        public bool IsRest { get; set; }            
        public bool ShowHours => !IsRest;
    }
}
