namespace ClockNestsApp.MVVM.Models.RingfencedCostCentreModels
{
    public class RingfencedCostCentre
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public decimal Ringfence { get; set; }
        public bool OutOfBounds { get; set; }
    }
}
