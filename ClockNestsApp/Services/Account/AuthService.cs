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

        public AuthService(IHttpClientFactory httpClient, Security security)
        {
            _httpClient = httpClient;
            _security = security;
        }

        public async Task<LoginResult> LoginAsync(LoginViewModels login)
        {
            try
            {
                var client = _httpClient.CreateClient("ClockNestClient");

                var saltResponse = await client.PostAsJsonAsync("clocknest/account/usersaltbyusername/get",login.Username);

                var saltJson = await saltResponse.Content.ReadAsStringAsync();

                string? userSalt;

                try
                {
                    userSalt = JsonSerializer.Deserialize<string>(saltJson);
                }
                catch (JsonException)
                {
                    userSalt = saltJson.Trim().Trim('"');
                }

                if (string.IsNullOrWhiteSpace(userSalt))
                    return Failed("Invalid user salt.");

                var user = new User
                {
                    UserName = login.Username,
                    Password = _security.HashPassword(login.Password, userSalt)
                };
                var authResponse = await client.PostAsJsonAsync("clocknest/account/login",user);

                if (!authResponse.IsSuccessStatusCode)
                    return Failed("Authentication failed.");

                var authJson = await authResponse.Content.ReadAsStringAsync();

                var loginResponse = JsonSerializer.Deserialize<LoginResponse>(
                    authJson,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                var response = await client.PostAsJsonAsync("clocknest/account/loginmobileapp",user);
                var mjson = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                    return Failed("Authentication failed.");

                var mobileDetails = await response.Content
                    .ReadFromJsonAsync<MobileAppLoginDetails>(
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                if (mobileDetails == null || mobileDetails.UserId <= 0)
                    return Failed("Invalid mobile login response.");

                return new LoginResult
                {
                    Success = true,
                    User = new User
                    {
                        Id = mobileDetails.UserId,
                        UserName = login.Username,
                        EmployeeId = mobileDetails.EmployeeId,
                        CompanyId = mobileDetails.CompanyId
                    },
                    MobileAppDetails = mobileDetails,
                    RedirectAction = "/dashboard"
                };
            }
            catch (HttpRequestException)
            {
                return Failed("Unable to connect to the server.");
            }
            catch (JsonException)
            {
                return Failed("Invalid server response.");
            }
        }

        private static LoginResult Failed(string message)
        {
            return new LoginResult
            {
                Success = false,
                ErrorMessage = message
            };
        }
    }
}