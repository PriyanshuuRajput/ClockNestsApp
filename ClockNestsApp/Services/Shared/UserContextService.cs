using ClockNestsApp.MVVM.Models;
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

        public User? CurrentEmployee { get; private set; }

        public void SetSession(MobileAppLoginDetails details, User? employee = null)
        {
            loggedInUser = details;
            if (employee != null)
                CurrentEmployee = employee;   
        }

        public void ClearSession()
        {
            loggedInUser = null;
            CurrentEmployee = null;
        }
    }
}
