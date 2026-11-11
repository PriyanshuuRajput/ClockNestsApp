namespace ClockNestsApp.MVVM.Models.AccountModels
{
    public class PasswordChangeModels
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;

        public int Id { get; set; }
        public bool IsResetPassword { get; set; }
        public int CompanyId { get; set; }
        public string? AuthCode { get; set; }
    }

    public class PasswordChangeData
    {
        public string? Username { get; set; }
        public int UserId { get; set; }
        public int CompanyId { get; set; }
        public bool IsResetPassword { get; set; }
        public string? AuthCode { get; set; }
    }
}
   