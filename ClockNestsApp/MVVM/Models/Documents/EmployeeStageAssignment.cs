using ClockNestsApp.Common;

namespace ClockNestsApp.MVVM.Models.Documents
{
    public class EmployeeStageAssignment
    {
        public int EmployeeId { get; set; }
        public int StageId { get; set; }
        public string? StageName { get; set; }
        public int SequenceNo { get; set; }
        public int AssignmentId { get; set; }
        public string? AssignmentName { get; set; }
        public string? LinkName { get; set; }
        public string? LinkPath { get; set; }
        public int CompanyDocumentId { get; set; }
        public bool UploadDocument { get; set; }
        public int EmployeeDocumentId { get; set; }
        public int StageAssignmentId { get; set; }
        public int EmployeeAssignmentId { get; set; }
        public string? EmployeeSigned { get; set; }
        public DateTime? EmployeeActioned { get; set; }
       
        public string EmployeeActionedDisplay => EmployeeActioned.HasValue ?
            EmployeeActioned.Value.GetRegionFormat() + " " + EmployeeActioned.Value.ToString("HH:mm:ss")
            : string.Empty;

        public bool IsNotSigned => string.IsNullOrEmpty(EmployeeSigned);

        public bool IsSigned => !string.IsNullOrEmpty(EmployeeSigned);
        public bool IsSignDisabled => !(UploadDocument && EmployeeDocumentId == 0);
    }
}

