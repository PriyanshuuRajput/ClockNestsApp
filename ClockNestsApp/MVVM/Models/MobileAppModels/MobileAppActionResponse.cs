using ClockNestsApp.MVVM.Models.EmployeeModels;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.WeeklySummaryModels;

namespace ClockNestsApp.MVVM.Models.MobileAppModels
{
    public class MobileAppActionResponse
    {
        public MobileAppActionResponse()
        {

            //Entitlements = new List<SelfServiceEntitlement>();
            //RequestedHolidays = new List<AbsenteeRecord>();
            WeeklySummary = new List<WeeklySummary>();
            //Announcements = new List<Announcement>();
            //EmployeeAnnouncements = new List<EmployeeAnnouncement>();
            //Visitors = new List<Visitor>();
            //Activities = new List<Activity>();
            //CostCentres = new List<CostCentre>();
            //ShapePayments = new List<ShapePayment>();
            //PayrollPayments = new List<PayrollPayment>();
            //HolidayThreshold = new HolidayThreshold();
            Employees = new List<Employee>();
            //RingfencedCostCentres = new List<RingfencedCostCentre>();
            //QuestionTypes = new List<QuestionType>();
            //EmployeeUserFaceRecognitionDetails = new List<EmployeeUserFaceRecognitionDetails>();
            //WorkRecords = new List<WorkRecord>();
            //ApiResponse = new ApiResponse();

        }

        public bool HasAccessChanged { get; set; }
        public DateTime? ClockingTime { get; set; }
        public bool NotesAdded { get; set; }
        public bool RegisteredForFacialRecognition { get; set; }
        public bool ClockInPhotoSent { get; set; }
        public bool HasDoneOvertime { get; set; }
        public bool OvertimeReasonIdSent { get; set; }
        public bool VisitorModuleNewVisitorSent { get; set; }
        //public Visitor VisitorModuleNewVisitor { get; set; }
        public bool VisitorModuleEmployeeOnOffSiteSent { get; set; }
      //  public EmployeeOnOffSiteDetails VisitorModuleEmployeeOnOffSiteDetails { get; set; }
      //  public List<SelfServiceEntitlement> Entitlements { get; set; }

       // public List<AbsenteeRecord> RequestedHolidays { get; set; }

        public string HolidayRequestResponseStatus { get; set; }

        public List<WeeklySummary> WeeklySummary { get; set; }

        //public HolidayThreshold HolidayThreshold { get; set; }

        //public List<Announcement> Announcements { get; set; }
        //public List<EmployeeAnnouncement> EmployeeAnnouncements { get; set; }

        //public List<Visitor> Visitors { get; set; }
        //public List<EmployeeOnOffSiteDetails> EmployeesOnOffSite { get; set; }

        //public List<ShapePayment> ShapePayments { get; set; }

        //public List<PayrollPayment> PayrollPayments { get; set; }

        //public List<Activity> Activities { get; set; }

        //public List<CostCentre> CostCentres { get; set; }

        //public ShapeCompany ShapeCompany { get; set; }

        //public PayrollCompany PayrollCompany { get; set; }

        //public CostCentre CostCentreByBarcode { get; set; }

        public byte[] PayslipByteArray { get; set; }
        public byte[] P60ByteArray { get; set; }

        public byte[] PbikByteArray { get; set; }

        public bool IsUploadComplete { get; set; }

        public bool IsAbsenteeRecordDeleted { get; set; }
        public bool IsEmployeeAvailableOnDateSaved { get; set; }

        public PasswordPolicyType PasswordPolicyType { get; set; }
        public bool EnableLockOnTablet { get; set; }
        public bool IsTabletLockPin { get; set; }

        public List<Employee> Employees { get; set; }
        //public CompanyDocument CompanyDocument { get; set; }

        public int SignedStageAssignmentId { get; set; }
        public bool ActionComplete { get; set; }
        public bool EntitlementsInHours { get; set; }
        //public List<RingfencedCostCentre> RingfencedCostCentres { get; set; }
        //public List<QuestionType> QuestionTypes { get; set; }
        //public QuestionsWithAnswers QuestionsWithAnswers { get; set; }
        public bool IsQuestionsAnswered { get; set; }
        //public List<EmployeeUserFaceRecognitionDetails> EmployeeUserFaceRecognitionDetails { get; set; }
        //public AbsencePeriod EntitlementDetails { get; set; }
        public bool IsUserMobileAppVersionLatest { get; set; }

        //public List<WorkRecord> WorkRecords { get; set; }

        public MobileAppHomeScreen MobileAppHomeScreen { get; set; }

        public byte[] EmployeePhotoByteArray { get; set; }

        public bool IsUserPushNotificationTokenUpdated { get; set; }
        //public ApiResponse ApiResponse { get; set; }

    }
}
