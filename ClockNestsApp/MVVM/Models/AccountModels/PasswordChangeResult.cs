namespace ClockNestsApp.MVVM.Models.AccountModels
{
    public class PasswordChangeResult
    {
        public bool Success { get; set; }

        public string? ErrorMessage { get; set; }

        public string? RedirectAction { get; set; }
    }
}
