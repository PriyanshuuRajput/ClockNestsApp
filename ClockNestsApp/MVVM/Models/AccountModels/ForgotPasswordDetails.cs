namespace ClockNestsApp.MVVM.Models.AccountModels
{
    public class ForgotPasswordDetails
    {
        public int UserId { get; set; }

        public string? Email { get; set; }

        public string? FullName { get; set; }

        public string? AuthorisationCode { get; set; }
    }
}
