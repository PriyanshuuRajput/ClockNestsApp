using ClockNestsApp.Common;

namespace ClockNestsApp.MVVM.Models.AnnouncementModels
{
    public class EmployeeAnnouncement
    {
        public int Id { get; set; }
        public int AnnouncementId { get; set; }
        public int EmployeeId { get; set; }
        public bool Actioned { get; set; }
        public DateTime? ActionedAt { get; set; }
        public bool IsDocument { get; set; }
        public bool IsDocumentRead { get; set; }
        public DateTime? DocumentReadAt { get; set; }
        public int CompanyId { get; set; }
        public int CreatedByUserId { get; set; }
        public DateTime CreatedDate { get; set; }
        public Annoucements? Announcement { get; set; }
        public string? Username { get; set; }
        public string? Message { get; set; }

        public string CreatedDateDisplay => $"{CreatedDate.GetRegionFormat()} {CreatedDate:HH:mm:ss}";

        public string PartMessage => Message is { Length: > 30 } ? Message[..30] + "…" : Message ?? string.Empty;
    }
}