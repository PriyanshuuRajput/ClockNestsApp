using ClockNestsApp.MVVM.Models.AbsenteeRecordModels;
using ClockNestsApp.MVVM.Models.AnnouncementModels;
using ClockNestsApp.MVVM.Models.Documents;
using ClockNestsApp.MVVM.Models.EmployeeModels;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.Holiday;
using ClockNestsApp.MVVM.Models.LeaveRequest;
using ClockNestsApp.MVVM.Models.RingfencedCostCentreModels;
using ClockNestsApp.MVVM.Models.WeeklySummaryModels;
using ClockNestsApp.MVVM.Models.WorkRecordModels;

namespace ClockNestsApp.MVVM.Models.MobileAppModels
{
    public class MobileAppActionResponse
    {
        public bool HasAccessChanged { get; set; }
        public DateTime? ClockingTime { get; set; }
        public bool NotesAdded { get; set; }
        public bool RegisteredForFacialRecognition { get; set; }
        public bool ClockInPhotoSent { get; set; }
        public bool HasDoneOvertime { get; set; }
        public bool OvertimeReasonIdSent { get; set; }
        public bool VisitorModuleNewVisitorSent { get; set; }
        // public VisitorModule.Visitor VisitorModuleNewVisitor { get; set; }
        public bool VisitorModuleEmployeeOnOffSiteSent { get; set; }
        // public VisitorModule.EmployeeOnOffSiteDetails VisitorModuleEmployeeOnOffSiteDetails { get; set; }
        public List<SelfServiceEntitilement>? Entitlements { get; set; }
        public List<AbsenteeRecord>? RequestedHolidays { get; set; }
        public string? HolidayRequestresponsestatus { get; set; }
        public List<WeeklySummary>? WeeklySummary { get; set; }
        public HolidayThreshold? HolidayThreshold { get; set; }
        public List<EmployeeAnnouncement>? EmployeeAnnouncements { get; set; }
        public List<Annoucements>? Announcements { get; set; }
        //public List<VisitorModule.Visitor> Visitors { get; set; }
        //public List<VisitorModule.EmployeeOnOffSiteDetails> EmployeesOnOffSite { get; set; }
        //public List<Payslip.PayrollPayment> PayrollPayments { get; set; }
        //public List<Payslip.ShapePayment> ShapePayments { get; set; }
        //public List<Activity> Activities { get; set; }
        //public List<CostCentre> CostCentres { get; set; }
        //public Payslip.PayrollCompany PayrollCompany { get; set; }

        //public CostCentre CostCentreByBarcode { get; set; }

        public Byte[] PayslipByteArray { get; set; }

        public bool IsUploadComplete { get; set; }
        public bool IsAbsenteeRecordDeleted { get; set; }
        public bool IsEmployeeAvailableOnDateSaved { get; set; }

        public PasswordPolicyType PasswordPolicyType { get; set; }

        public bool EnableLockOnTablet { get; set; }
        public bool IsTabletLockPin { get; set; }
        public List<Employee>? Employees { get; set; }

        public CompanyDocument? CompanyDocument { get; set; }

        public int SignedStageAssignmentId { get; set; }

        public bool EntitlementsInHours { get; set; }

        public List<RingfencedCostCentre>? RingfencedCostCentres { get; set; }
        //public List<QuestionType> QuestionTypes { get; set; }
        //public QuestionsWithAnswers QuestionsWithAnswers { get; set; }

        //public bool IsQuestionsAnswered { get; set; }
        //public List<EmployeeUserFaceRecognitionDetails> EmployeeUserFaceRecognitionDetails { get; set; }
        public AbsencePeriod? EntitlementDetails { get; set; }
        public bool IsUserMobileAppVersionLatest { get; set; } = true;
        public List<WorkRecord>? WorkRecords { get; set; }
        public MobileAppHomeScreen? MobileAppHomeScreen { get; set; }
        public byte[]? EmployeePhotoByteArray { get; set; }
        public ApiResponse? ApiResponse { get; set; }

    }
    public class ApiResponse
    {
        public bool Status { get; set; }
        public bool IsClockingBlocked { get; set; }
        public string? Reason { get; set; }
    }
}
