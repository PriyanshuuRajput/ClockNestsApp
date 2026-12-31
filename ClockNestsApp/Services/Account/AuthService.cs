using ClockNestsApp.MVVM.Models;
using ClockNestsApp.MVVM.Models.AccountModels;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.ViewModels.AccountViewModels;
using ClockNestsApp.MVVM.ViewModels.EmailModels;
using ClockNestsApp.Services.Shared;
using Plugin.Firebase.CloudMessaging;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClockNestsApp.Services.Account
{
    public class AuthService
    {
        private const string TokenKey = "auth_token";
        private const string UsernameKey = "login_username";
        public const string RememberedUserKey = "remembered_username";
        private const string BaseUrl = "https://hatchdesk-001-site1.ftempurl.com";
        private const string ConnectionError = "Unable to connect to the server.";
        private const string ResponseError = "Invalid server response.";

        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        private readonly IHttpClientFactory _httpClient;
        private readonly Security _security;
        private readonly UserContextService _userContextService;
        private readonly BiometricService _biometric;

        public AuthService(IHttpClientFactory httpClient, Security security, UserContextService userContextService, BiometricService biometric)
        {
            _httpClient = httpClient;
            _security = security;
            _userContextService = userContextService;
            _biometric = biometric;
        }

        private HttpClient CreateClient() => _httpClient.CreateClient("ClockNestClient");

        // ---------- Login / logout ----------

        public async Task<LoginResult> LoginAsync(LoginViewModels login, bool useSavedCredentials = false)
        {
            try
            {
                var client = CreateClient();
                var username = login.Username;
                string hash;

                SecureStorage.Default.Remove(TokenKey);

                if (useSavedCredentials)
                {
                    var saved = await _security.GetSavedCredentialsAsync();
                    if (saved is null)
                        return Failed("No saved credentials. Please sign in with your password.");

                    username = saved.Value.User;
                    hash = saved.Value.Hash;
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(login.Password))
                        return Failed("Enter your username and password.");

                    var salt = await GetSaltAsync(client, username);
                    if (string.IsNullOrWhiteSpace(salt))
                        return Failed("Invalid username or password.");

                    hash = _security.HashPassword(login.Password, salt);
                }

                var user = new User { UserName = username, Password = hash };

                using var authResponse = await client.PostAsJsonAsync("clocknest/account/login", user);
                if (!authResponse.IsSuccessStatusCode)
                {
                    if (useSavedCredentials &&
                        authResponse.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
                        _security.DeleteCredentials();

                    return Failed("Authentication failed.");
                }

                var auth = await authResponse.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
                if (string.IsNullOrWhiteSpace(auth?.Token))
                    return Failed("Authentication token not received.");

                await SecureStorage.Default.SetAsync(TokenKey, auth.Token);

                using var response = await client.PostAsJsonAsync("clocknest/account/loginmobileapp", user);
                if (!response.IsSuccessStatusCode)
                    return FailedAfterToken("Authentication failed.");

                var details = await response.Content.ReadFromJsonAsync<MobileAppLoginDetails>(JsonOptions);
                if (details == null || details.UserId <= 0)
                    return FailedAfterToken("Invalid mobile login response.");

                _userContextService.SetSession(details);
                await SecureStorage.Default.SetAsync(UsernameKey, username);

                await _biometric.OnSignedInAsync(username, hash);

                // Pre-fills the username on the next sign-in
                Preferences.Default.Set(RememberedUserKey, username);

                _ = RegisterPushTokenAsync(client, details.UserId);

                return new LoginResult
                {
                    Success = true,
                    User = new User
                    {
                        Id = details.UserId,
                        UserName = username,
                        EmployeeId = details.EmployeeId,
                        CompanyId = details.CompanyId
                    },
                    MobileAppDetails = details,
                    RedirectAction = "/dashboard"
                };
            }
            catch (Exception ex) when (IsNetworkError(ex)) { return FailedAfterToken(ConnectionError); }
            catch (JsonException) { return FailedAfterToken(ResponseError); }
        }

        public Task<bool> HasSavedCredentialsAsync() => _security.HasSavedCredentialsAsync();

        public void Logout(bool clearSavedCredentials = false)
        {
            SecureStorage.Default.Remove(TokenKey);
            _userContextService.ClearSession();
            _biometric.ClearSession();

            if (clearSavedCredentials)
                _security.DeleteCredentials();
        }

        // ---------- Forgot / reset password ----------

        public async Task<ForgotPasswordResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            static ForgotPasswordResult Fail(string message) => new() { IsSuccess = false, ErrorMessage = message };

            try
            {
                using var response = await CreateClient().PostAsJsonAsync("clocknest/account/forgotpasswordv2/post", model.Email);
                if (!response.IsSuccessStatusCode)
                    return Fail("Unable to process password reset.");

                var details = await response.Content.ReadFromJsonAsync<ForgotPasswordDetails>(JsonOptions);
                if (string.IsNullOrWhiteSpace(details?.AuthorisationCode))
                    return Fail("Invalid password reset response.");

                var email = await ForgotPasswordEmail(details);
                using var emailResponse = await SendEmail(email);

                return emailResponse.IsSuccessStatusCode
                    ? new ForgotPasswordResult { IsSuccess = true }
                    : Fail("Unable to send reset email.");
            }
            catch (Exception ex) when (IsNetworkError(ex)) { return Fail(ConnectionError); }
            catch (JsonException) { return Fail(ResponseError); }
        }

        public async Task<bool> ValidatePasswordToken(string? authCode, int id)
        {
            if (string.IsNullOrWhiteSpace(authCode))
                return false;

            try
            {
                using var response = await PostResetTokenAsync(authCode, id);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex) when (IsNetworkError(ex)) { return false; }
        }

        public async Task<PasswordChangeData?> PasswordReset(string authCode, int id)
        {
            try
            {
                using var response = await PostResetTokenAsync(authCode, id);
                if (!response.IsSuccessStatusCode)
                    return null;

                var user = await response.Content.ReadFromJsonAsync<User>(JsonOptions);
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
            catch (Exception ex) when (IsNetworkError(ex) || ex is JsonException)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                return null;
            }
        }

        // ---------- Change password ----------

        public async Task<PasswordPolicyType> GetPasswordPolicyTypeAsync(int companyId)
        {
            using var response = await CreateClient().PostAsJsonAsync("clocknest/generic/systemconfig/get", companyId);
            response.EnsureSuccessStatusCode();

            var config = await response.Content.ReadFromJsonAsync<SystemConfig>(JsonOptions);
            return config?.PasswordPolicyTypeId is { } id ? (PasswordPolicyType)id : PasswordPolicyType.Basic;
        }

        public async Task<PasswordChangeResult> PasswordChange(PasswordChangeModels model)
        {
            static PasswordChangeResult Fail(string message) => new() { Success = false, ErrorMessage = message };

            try
            {
                if (model.IsResetPassword && !await ValidatePasswordToken(model.AuthCode, model.Id))
                    return Fail("Password reset link is invalid or expired.");

                var policy = await GetPasswordPolicyTypeAsync(model.CompanyId);
                if (!_security.DoesPasswordMatchPolicy(policy, model.Password, model.Username))
                    return Fail("Password does not meet the password rules.");

                var client = CreateClient();
                var salt = await GetSaltAsync(client, model.Username);
                if (string.IsNullOrWhiteSpace(salt))
                    return Fail("Unable to retrieve password salt.");

                using var response = await client.PostAsJsonAsync("clocknest/account/changepassword/post", new User
                {
                    Id = model.Id,
                    UserName = model.Username,
                    Password = _security.HashPassword(model.Password, salt),
                    CompanyId = model.CompanyId
                });

                if (response.StatusCode == HttpStatusCode.Conflict)
                    return Fail("New password cannot be the same as your old password.");

                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    return Fail(string.IsNullOrWhiteSpace(error) ? "Password update failed." : error);
                }

                return new PasswordChangeResult { Success = true, RedirectAction = "/login" };
            }
            catch (Exception ex) when (IsNetworkError(ex)) { return Fail(ConnectionError); }
            catch (JsonException) { return Fail(ResponseError); }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                return Fail("Couldn't change the password. Please try again.");
            }
        }

        // ---------- Email ----------

        public Task<HttpResponseMessage> SendEmail(EmailDetails emailDetails) => CreateClient().PostAsJsonAsync("clocknest/email/post", emailDetails);

        public Task<EmailDetails> ForgotPasswordEmail(ForgotPasswordDetails details) =>
            GenerateEmail(new ForgotPasswordEmailViewModel
            {
                Subject = "Reset Password",
                To = details.Email,
                FullName = details.FullName,
                PasswordResetUrl = $"{BaseUrl}/reset-password/{details.AuthorisationCode}/{details.UserId}"
            }, EmailDetails.EmailToOptions.AsSpecified);

        public async Task<EmailDetails> GenerateEmail(ForgotPasswordEmailViewModel model, EmailDetails.EmailToOptions emailToOption)
        {
            return new EmailDetails
            {
                To = model.To,
                Subject = model.Subject,
                Body = await RenderForgotPasswordEmailAsync(model),
                IsBodyHtml = true,
                EmailToOption = emailToOption
            };
        }

        // ---------- Helpers ----------

        private static async Task<string?> GetSaltAsync(HttpClient client, string username)
        {
            using var response = await client.PostAsJsonAsync("clocknest/account/usersaltbyusername/get", username);
            if (!response.IsSuccessStatusCode)
                return null;

            var text = await response.Content.ReadAsStringAsync();
            try { return JsonSerializer.Deserialize<string>(text); }
            catch (JsonException) { return text.Trim().Trim('"'); }
        }

        private Task<HttpResponseMessage> PostResetTokenAsync(string authCode, int id) =>
            CreateClient().PostAsJsonAsync("clocknest/account/forgotpasswordvalidation/post",
                new ForgotPasswordDetails { UserId = id, AuthorisationCode = authCode });

        private static async Task<string> RenderForgotPasswordEmailAsync(ForgotPasswordEmailViewModel model)
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync("_ForgotPassword.html");
            using var reader = new StreamReader(stream);
            var html = await reader.ReadToEndAsync();

            return html
                .Replace("{{FullName}}", WebUtility.HtmlEncode(model.FullName ?? ""))
                .Replace("{{PasswordResetUrl}}", model.PasswordResetUrl ?? "#");
        }

        private static async Task RegisterPushTokenAsync(HttpClient client, int userId)
        {
            try
            {
                var token = await CrossFirebaseCloudMessaging.Current.GetTokenAsync();
                if (string.IsNullOrWhiteSpace(token)) return;

                await client.PostAsJsonAsync("clocknest/mobileapp/saveuserpushnotificationtoken/post",
                    new MobileAppAction { UserId = userId, UserPushNotificationToken = token });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Push notification registration failed: {ex.Message}");
            }
        }

        private static bool IsNetworkError(Exception ex) => ex is HttpRequestException or TaskCanceledException;

        private static LoginResult Failed(string message) => new() { Success = false, ErrorMessage = message };

        private static LoginResult FailedAfterToken(string message)
        {
            SecureStorage.Default.Remove(TokenKey);
            return Failed(message);
        }
    }
}