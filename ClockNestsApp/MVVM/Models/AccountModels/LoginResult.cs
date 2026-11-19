using ClockNestsApp.MVVM.Models.MobileAppModels;

namespace ClockNestsApp.MVVM.Models.AccountModels
{
    public  class LoginResult
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public string? RedirectAction { get; set; }
        public User? User { get; set; }
        public MobileAppLoginDetails? MobileAppDetails { get; set; }
    }
}
