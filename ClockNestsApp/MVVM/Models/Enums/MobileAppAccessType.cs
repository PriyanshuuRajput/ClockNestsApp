using System;
using System.Collections.Generic;
using System.Text;

namespace ClockNestsApp.MVVM.Models.Enums
{
    public enum MobileAppAccessType
    {
        MobileApp = 1,
        DisableGeoLocationTracking = 2,
        AllowSupervisorEmployeeClockIn = 3,
        EnableFacialRecognition = 4,
        EnableFacialRecognitionOnClockIn = 5,
        ProvideOvertimeReason = 6,
        LoosenFacialCheckButRaiseException = 7,
        DisableClockInOut = 8,
        HideSendNote = 9,
        HideHolidays = 10,
        HideTimesheet = 11,
        HideAnnoucements = 12,
        HidePayslips = 13,
        HideUpload = 14,
        HideIncident = 15,
        HideWorkflow = 16,
        HideQuestions = 17,
        EnableOfflineData = 18,
        EnableForceActivitySelection = 19,
        HideSettings = 20,
        HideChangeCostCentre = 21,
        HideChangeActivity = 22,
        EnhancedSecurityForFacialRecognition = 23,
        AllowClockInOutside = 24
    }
}
