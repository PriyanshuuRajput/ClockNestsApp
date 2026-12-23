namespace ClockNestsApp.MVVM.Models.WorkRecordModels
{
    public class CostCentre
    {
        public int? Id { get; set; }
        public string? Name { get; set; }
        public int? TerminalCode { get; set; }
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
    }
}
