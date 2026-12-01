using ClockNestsApp.MVVM.Models.Enums;

namespace ClockNestsApp.MVVM.Models.IncidentUploadModels
{
    public class IncidentUploads
    {
        public IncidentUploads()
        {

            Photos = new List<byte[]>();
        }
        public IncidentUploadType UploadType { get; set; }
        public List<byte[]> Photos { get; set; }
        public string Name { get; set; }
        public string Notes { get; set; }
        public string Location { get; set; }
        public string FilePath { get; set; }
        public byte[] FileBytes { get; set; }
        public int EmployeeId { get; set; }
        public int CompanyId { get; set; }
    }
}

