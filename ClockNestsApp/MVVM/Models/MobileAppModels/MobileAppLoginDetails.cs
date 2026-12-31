using ClockNestsApp.MVVM.Models.Documents;
using ClockNestsApp.MVVM.Models.EmployeeModels;
using ClockNestsApp.MVVM.Models.Holiday;
using ClockNestsApp.MVVM.Models.WorkRecordModels;
namespace ClockNestsApp.MVVM.Models.MobileAppModels
{
    public class MobileAppLoginDetails
    {
        public string? CompanyName { get; set; }

        public string? EmployeeName { get; set; }

        public int UserId { get; set; }

        public int? EmployeeId { get; set; }

        public DateTime? ClockInTime { get; set; }

        public DateTime? BreakStartTime { get; set; }

        public bool IsClockedIn { get; set; }

        public bool IsOnBreak { get; set; }

        //public List<Activity> Activities { get; set; } = new();

        public List<CostCentre> CostCentres { get; set; } = new();

        public List<MobileAppAccessType> MobileAppAccess { get; set; } = new();

        //public List<ManagerAppAccessType> ManagerAppAccess { get; set; } = new();

        public List<Employee> OtherEmployees { get; set; } = new();

        public bool IsRegisteredForFaceRecognition { get; set; }

        public string? FaceRecognitionPersonId { get; set; }

        public int CompanyId { get; set; }

        //public List<EmployeeUserFaceRecognitionDetails> EmployeeUserFaceRecognitionDetails{ get; set; } = new();

        //public List<OvertimeReason> OvertimeReasons { get; set; } = new();

        public List<Absence> HolidayTypes { get; set; } = new();

        public List<Absence> AbsenceRequestedTypes { get; set; } = new();

        public bool IsVisitorModuleUser { get; set; }

        public bool UseBarcodeScannerInMobileApp { get; set; }

        public bool HideCustomHolidays { get; set; }

        public string? UserPushNotificationToken { get; set; }

        public bool IsPasswordChangeRequired { get; set; }

        //public List<LicenceModuleType> LicenceModules { get; set; } = new();

        //public PasswordPolicyType PasswordPolicyType { get; set; }

        public int? ManagerAppFireReportTagId { get; set; }

        public bool EnableFacialRecognitionSpotCheck { get; set; }

        public List<Process> Processes { get; set; } = new();

        public byte FaceVerificationEnhancedMode { get; set; }
    } 
}
