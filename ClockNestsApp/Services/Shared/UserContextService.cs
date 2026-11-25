using ClockNestsApp.MVVM.Models.MobileAppModels;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClockNestsApp.Services.Shared
{
    public class UserContextService
    {
        public MobileAppLoginDetails? loggedInUser { get; private set; }

        public bool IsLoggedIn => loggedInUser != null;

        public int UserId => loggedInUser?.UserId ?? 0;

        public int? EmployeeId => loggedInUser?.EmployeeId;

        public int CompanyId => loggedInUser?.CompanyId ?? 0;

        public List<MobileAppAccessType> MobileAppAccess => loggedInUser?.MobileAppAccess ?? new List<MobileAppAccessType>();

        public void SetSession(MobileAppLoginDetails details)
        {
            loggedInUser = details;
        }

        public void ClearSession()
        {
            loggedInUser = null;
        }
    }
}
