using ClockNestsApp.MVVM.Models.AccountModels;
using ClockNestsApp.Services.Account;
using System.ComponentModel.DataAnnotations;

namespace ClockNestsApp.MVVM.ViewModels.AccountViewModels
{
    public class ForgotPasswordViewModel
    {
        private readonly AuthService _authService;
        public ForgotPasswordViewModel(AuthService authService)
        {
            _authService = authService;
        }
        [EmailAddress]
        public string Email { get; set; }
        public bool? IsSuccess { get; set; }
        public async Task<ForgotPasswordResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            return await _authService.ForgotPassword(model);
        }
    }
}
