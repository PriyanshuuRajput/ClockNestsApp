using ClockNestsApp.MVVM.ViewModels.EmailModels;

namespace ClockNestsApp.MVVM.ViewModels.AccountViewModels
{
    public class ForgotPasswordEmailViewModel : EmailBaseModel
    {
        public string? PasswordResetUrl { get; set; }
        public string? FullName { get; set; }
    }
}
