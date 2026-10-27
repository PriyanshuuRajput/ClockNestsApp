using ClockNestsApp.MVVM.Models;
using ClockNestsApp.MVVM.Models.AccountModels;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClockNestsApp.Services.Account
{
    public class AuthService
    {
        private readonly IHttpClientFactory _httpClient;
        private readonly Security _security;
        public AuthService(IHttpClientFactory httpClient , Security security)
        {
            _httpClient = httpClient;
            _security = security;
        }

        public async Task<LoginResult> LoginAsync(LoginViewModels login, string ReturnUrl)
        {
            try
            {
                //var companyRequiresTwoFactorAuth = false;
                //int? companySystemDaysRemaining = null;
                //var systemLicenceDueToExpire = false;

                var client = _httpClient.CreateClient("ClockNestClient");
                var saltResponse = await client.PostAsJsonAsync("clocknest/account/usersaltbyusername/get",login.Username);
                var saltJson = await saltResponse.Content.ReadAsStringAsync();
                if (!saltResponse.IsSuccessStatusCode)
                {
                    return new LoginResult
                    {
                        Success = false,
                        ErrorMessage = "Unable to retrieve user salt."
                    };
                }

                string? userSalt;
                try
                {
                    userSalt = JsonSerializer.Deserialize<string>(saltJson);
                }
                catch (JsonException)
                {
                    userSalt = saltJson.Trim();
                }

                if (string.IsNullOrWhiteSpace(userSalt))
                {
                    return new LoginResult
                    {
                        Success = false,
                        ErrorMessage = "Invalid user salt response."
                    };
                }


                var hashedPassword = _security.HashPassword(login.Password, userSalt);

                var user = new User
                {
                    UserName = login.Username,
                    Password = hashedPassword
                };

                var response = await client.PostAsJsonAsync("clocknest/account/login", user);
                if (!response.IsSuccessStatusCode)
                {
                    return new LoginResult
                    {
                        Success = false,
                        ErrorMessage = "Authentication failed."
                    };
                }

                var responseContent = await response.Content.ReadAsStringAsync();

                var loginResponse = JsonSerializer.Deserialize<LoginResponse>(responseContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                User? userData = loginResponse?.User;

                if (userData == null)
                {
                    userData = JsonSerializer.Deserialize<User>(responseContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                }

                if (userData == null)
                {
                    return new LoginResult
                    {
                        Success = false,
                        ErrorMessage = "Invalid login response."
                    };
                }

                return new LoginResult
                {
                    Success = true,
                    User = userData,
                    RedirectAction = "/dashboard"
                };
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
    }
}
