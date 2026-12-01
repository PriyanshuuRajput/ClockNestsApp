using ClockNestsApp.MVVM.Models;
using ClockNestsApp.MVVM.Models.AccountModels;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.MVVM.ViewModels.EmailModels;
using ClockNestsApp.Services.Shared;
using Plugin.Firebase.CloudMessaging;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClockNestsApp.Services.Account
{
    public class AuthService
    {
        private readonly IHttpClientFactory _httpClient;
        private readonly Security _security;
        private readonly UserContextService _userContextService;

        public AuthService(IHttpClientFactory httpClient, Security security , UserContextService userContextService)
        {
            _httpClient = httpClient;
            _security = security;
            _userContextService = userContextService;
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

                if (loginResponse == null || string.IsNullOrWhiteSpace(loginResponse.Token))
                {
                    return Failed("Authentication token not received.");
                }

                // Securely save JWT token
                await SecureStorage.SetAsync("auth_token", loginResponse.Token);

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

                _userContextService.SetSession(mobileDetails);

                // Register push notification token
                try
                {
                   var pushToken = await GetFcmTokenAsync();

                    if (!string.IsNullOrWhiteSpace(pushToken))
                    {
                        var tokenRequest = new MobileAppAction
                        {
                            UserId = mobileDetails.UserId,
                            UserPushNotificationToken = pushToken
                        };

                        var tokenResponse = await client.PostAsJsonAsync("clocknest/mobileapp/saveuserpushnotificationtoken/post",
                            tokenRequest);

                        var tokenJson = await tokenResponse.Content.ReadAsStringAsync();

                        System.Diagnostics.Debug.WriteLine($"Push token API response: {tokenJson}");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Push notification registration failed: {ex.Message}");
                }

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
        public async Task<ForgotPasswordResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            try
            {
                var client = _httpClient.CreateClient("ClockNestClient");
                var response = await client.PostAsJsonAsync("clocknest/account/forgotpasswordv2/post",model.Email);
                if (!response.IsSuccessStatusCode)
                {
                    return new ForgotPasswordResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "Unable to process password reset."
                    };
                }
                var forgotPasswordDetails =await response.Content.ReadFromJsonAsync<ForgotPasswordDetails>(
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (forgotPasswordDetails == null || string.IsNullOrWhiteSpace(forgotPasswordDetails.AuthorisationCode))
                {
                    return new ForgotPasswordResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "Invalid password reset response."
                    };
                }

                var emailDetails = await ForgotPasswordEmail(forgotPasswordDetails);
                var emailResponse = await SendEmail(emailDetails);

                return new ForgotPasswordResult
                {
                    IsSuccess = emailResponse.IsSuccessStatusCode,
                    ErrorMessage = emailResponse.IsSuccessStatusCode ? null: "Unable to send reset email."
                };
            }
            catch (HttpRequestException)
            {
                return new ForgotPasswordResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Unable to connect to server."
                };
            }
            catch (JsonException)
            {
                return new ForgotPasswordResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Invalid server response."
                };
            }
        }
        public async Task<bool> ValidatePasswordToken(string? authCode, int id)
        {
            if (string.IsNullOrWhiteSpace(authCode))
                return false;

            try
            {
                var details = new ForgotPasswordDetails
                {
                    UserId = id,
                    AuthorisationCode = authCode
                };

                var client = _httpClient.CreateClient("ClockNestClient");

                var response = await client.PostAsJsonAsync("clocknest/account/forgotpasswordvalidation/post",details);

                return response.IsSuccessStatusCode;
            }
            catch (HttpRequestException)
            {
                return false;
            }
        }
        public async Task<PasswordChangeData?> PasswordReset(string authCode, int id)
        {
            var details = new ForgotPasswordDetails
            {
                UserId = id,
                AuthorisationCode = authCode
            };

            var client = _httpClient.CreateClient("ClockNestClient");

            var response = await client.PostAsJsonAsync("clocknest/account/forgotpasswordvalidation/post", details);

            if (!response.IsSuccessStatusCode)
                return null;

            var user = await response.Content.ReadFromJsonAsync<User>(
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (user == null)
                return null;

            return new PasswordChangeData
            {
                Username = user.UserName,
                UserId = user.Id,
                CompanyId = user.CompanyId ?? 0,
                IsResetPassword = true,
                AuthCode = authCode
            };
        }
        public async Task<PasswordChangeResult> PasswordChange(PasswordChangeModels model)
        {
            try
            {
                var client = _httpClient.CreateClient("ClockNestClient");
                if (model.IsResetPassword)
                {
                    bool isValid = await ValidatePasswordToken(model.AuthCode, model.Id);

                    if (!isValid)
                    {
                        return new PasswordChangeResult
                        {
                            Success = false,
                            ErrorMessage = "Password reset link is invalid or expired."
                        };
                    }
                }
                PasswordPolicyType passwordPolicyType = PasswordPolicyType.Basic;

                var configResponse = await client.PostAsJsonAsync("clocknest/generic/systemconfig/get",model.CompanyId);

                if (!configResponse.IsSuccessStatusCode)
                {
                    return new PasswordChangeResult
                    {
                        Success = false,
                        ErrorMessage = "Unable to retrieve password policy."
                    };
                }

                var systemConfig =
                    await configResponse.Content.ReadFromJsonAsync<SystemConfig>(
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                if (systemConfig?.PasswordPolicyTypeId != null)
                {
                    passwordPolicyType =
                        (PasswordPolicyType)systemConfig.PasswordPolicyTypeId.Value;
                }

                if (!_security.DoesPasswordMatchPolicy(passwordPolicyType,model.Password,model.Username))
                {
                    return new PasswordChangeResult
                    {
                        Success = false,
                        ErrorMessage =
                            $"Password does not match password policy: {passwordPolicyType}"
                    };
                }

                var saltResponse = await client.PostAsJsonAsync("clocknest/account/usersaltbyusername/get",model.Username);

                if (!saltResponse.IsSuccessStatusCode)
                {
                    return new PasswordChangeResult
                    {
                        Success = false,
                        ErrorMessage = "Unable to retrieve password salt."
                    };
                }

                var userSalt = await saltResponse.Content.ReadFromJsonAsync<string>();

                if (string.IsNullOrWhiteSpace(userSalt))
                {
                    return new PasswordChangeResult
                    {
                        Success = false,
                        ErrorMessage = "Invalid password salt."
                    };
                }

                string hashedPassword = _security.HashPassword(model.Password, userSalt);

                var user = new User
                {
                    Id = model.Id,
                    UserName = model.Username,
                    Password = hashedPassword,
                    CompanyId = model.CompanyId
                };

                var changeResponse = await client.PostAsJsonAsync("clocknest/account/changepassword/post",user);

                if (changeResponse.StatusCode ==
                    System.Net.HttpStatusCode.Conflict)
                {
                    return new PasswordChangeResult
                    {
                        Success = false,
                        ErrorMessage =
                            "New password cannot be the same as your old password."
                    };
                }

                if (!changeResponse.IsSuccessStatusCode)
                {
                    var error = await changeResponse.Content.ReadAsStringAsync();

                    return new PasswordChangeResult
                    {
                        Success = false,
                        ErrorMessage = string.IsNullOrWhiteSpace(error)
                            ? "Password update failed."
                            : error
                    };
                }

                return new PasswordChangeResult
                {
                    Success = true,
                    RedirectAction = "/login"
                };
            }
            catch (HttpRequestException)
            {
                return new PasswordChangeResult
                {
                    Success = false,
                    ErrorMessage = "Unable to connect to the server."
                };
            }
            catch (JsonException)
            {
                return new PasswordChangeResult
                {
                    Success = false,
                    ErrorMessage = "Invalid server response."
                };
            }
            catch (Exception ex)
            {
                return new PasswordChangeResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }
        public async Task<HttpResponseMessage> SendEmail(EmailDetails emailDetails)
        {
            var client = _httpClient.CreateClient("ClockNestClient");
            return await client.PostAsJsonAsync("clocknest/email/post", emailDetails);
        }
        public async Task<EmailDetails> ForgotPasswordEmail(ForgotPasswordDetails forgotPasswordDetails)
        {
            var baseUrl = GetBaseUrl();

            var forgotPasswordEmailViewModel = new ForgotPasswordEmailViewModel
            {
                Subject = "Reset Password",
                To = forgotPasswordDetails?.Email,
                FullName = forgotPasswordDetails.FullName,
                PasswordResetUrl = baseUrl + "/reset-password/" + forgotPasswordDetails.AuthorisationCode + "/" + forgotPasswordDetails.UserId
            };

            return await GenerateEmail(forgotPasswordEmailViewModel, EmailDetails.EmailToOptions.AsSpecified);
        }
        public async Task<EmailDetails> GenerateEmail(ForgotPasswordEmailViewModel emailModel, EmailDetails.EmailToOptions emailToOption)
        {
            var model = new ForgotPasswordEmailViewModel
            {
                FullName = emailModel.FullName,
                To = emailModel.To,
                PasswordResetUrl = emailModel.PasswordResetUrl,
                Subject = "Reset Your Password"
            };

            var htmlBody = await RenderForgotPasswordEmailAsync(model);

            var email = new EmailDetails
            {
                To = emailModel.To,
                Subject = emailModel.Subject,
                Body = htmlBody,
                IsBodyHtml = true,
                ImageCollection = null,
                ImagePath = null,
                EmailToOption = emailToOption
            };

            return email;
        }
        private string GetBaseUrl()
        {
            return "https://hatchdesk-001-site1.ftempurl.com";
        }
        private async Task<string> RenderForgotPasswordEmailAsync(ForgotPasswordEmailViewModel model)
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync("_ForgotPassword.html");
            using var reader = new StreamReader(stream);
            var html = await reader.ReadToEndAsync();
            return html.Replace("{{FullName}}", model.FullName ?? "").Replace("{{PasswordResetUrl}}", model.PasswordResetUrl ?? "#");
        }
        private static LoginResult Failed(string message)
        {
            return new LoginResult
            {
                Success = false,
                ErrorMessage = message
            };
        }
        private async Task<string?> GetFcmTokenAsync()
        {
            try
            {
                var token = await CrossFirebaseCloudMessaging.Current.GetTokenAsync();
                return token;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"FCM token error: {ex.Message}");
                return null;
            }
        }
    }
}