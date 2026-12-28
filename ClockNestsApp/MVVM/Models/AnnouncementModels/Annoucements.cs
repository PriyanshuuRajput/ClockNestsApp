namespace ClockNestsApp.MVVM.Models.AnnouncementModels
{
    public class Annoucements
    {
        public int Id { get; set; }
        public string? Message { get; set; }

        public byte[]? Document { get; set; }

        public string? Filename { get; set; }
        public string? ContentType { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}
