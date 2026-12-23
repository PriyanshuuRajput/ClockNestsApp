using ClockNestsApp.MVVM.Models.AbsenteeRecordModels;
using ClockNestsApp.MVVM.Models.ClockingModels;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.IncidentUploadModels;
using ClockNestsApp.MVVM.Models.TimeRegisterModels;
using EmployeeAvailableModel = ClockNestsApp.MVVM.Models.EmployeeAvailable.EmployeeAvailable;

namespace ClockNestsApp.MVVM.Models.MobileApp
{
    public class MobileAppAction
    {
        public MobileAppAction()
        {

            absenteeRecord = new AbsenteeRecord();
            absenteeRecords = new List<AbsenteeRecord>();
            EmployeeAvailable = new List<EmployeeAvailableModel>();
            //QuestionAnswers = new List<QuestionAnswer>();
        }
        public int UserId { get; set; }
        public int? EmployeeId { get; set; }
        public List<MobileAppModels.MobileAppAccessType> MobileAppAccess { get; set; }
        public ClockingInfo ClockingInfo { get; set; }
        public MobileAppActionType? MobileAppActionType { get; set; }
        public string Notes { get; set; }

        public string FaceRecognitionPersonId { get; set; }

        public byte[] PhotoBytes { get; set; }

        public int? OvertimeReasonId { get; set; }

        public bool RaiseFaceRecognitionException { get; set; }

        public AbsenteeRecord absenteeRecord { get; set; }

        public List<AbsenteeRecord> absenteeRecords { get; set; }

        public int CompanyId { get; set; }

        public int TimesheetWeekIncrement { get; set; }

        public int AnnouncementId { get; set; }

        //public Visitor VisitorForRegistration { get; set; }

        //public EmployeeOnOffSiteDetails EmployeeOnOffSite { get; set; }

        public string CostCentreBarcode { get; set; }

        public string UserPushNotificationToken { get; set; }

        //public ShapePayment ShapePayment { get; set; }

        public int ShapePayYear { get; set; }

        //public PayrollPayment PayrollPayment { get; set; }

        public IncidentUploads UploadDetails { get; set; }

        public List<EmployeeAvailableModel> EmployeeAvailable { get; set; }

        public string TabletLockPin { get; set; }

        public bool SaveClockInPhotoForSpotCheck { get; set; }

        public int CompanyDocumentId { get; set; }

        public int StageAssignmentId { get; set; }

        public bool HasSelectedCostCentreAtClockIn { get; set; }

        public int QuestionTypeId { get; set; }
        public List<EmployeeAvailableOnDate> EmployeeAvailableOnDates { get; set; }
        // public List<QuestionAnswer> QuestionAnswers { get; set; }

        public string MobileAppRecentVersionDetails { get; set; }
        public int? EmployeeShiftId { get; set; }
        public string Email { get; set; }
        public string TenId { get; set; }
    }
}
