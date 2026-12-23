using ClockNestsApp.MVVM.Models.Enums;
using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ClockNestsApp.Services.Account
{
    public class Security
    {
        private const string UserKey = "saved_username";
        private const string PassKey = "saved_password_hash";

        private readonly IConfiguration _configuration;
        public Security(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string HashPassword(string password, string salt)
        {
            var passwordByteArray = Encoding.UTF8.GetBytes(password + salt);
            var _pKey = "5dd04f9b91034b66be84fb807ccf4df1";
            var keyByteArray = Convert.FromBase64String(_pKey);

            using (var hmac = new HMACSHA256(keyByteArray))
            {
                var hmacPasswordByteArray = hmac.ComputeHash(passwordByteArray);
                var hashedPassword = Convert.ToBase64String(hmacPasswordByteArray);
                return hashedPassword;
            }
        }

        // ---- Remember me / biometric ----

        public async Task SaveCredentialsAsync(string username, string hashedPassword)
        {
            await SecureStorage.Default.SetAsync(UserKey, username);
            await SecureStorage.Default.SetAsync(PassKey, hashedPassword);
        }

        public async Task<(string User, string Hash)?> GetSavedCredentialsAsync()
        {
            try
            {
                var u = await SecureStorage.Default.GetAsync(UserKey);
                var p = await SecureStorage.Default.GetAsync(PassKey);
                return string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p) ? null : (u, p);
            }
            catch
            {
                // SecureStorage can throw if the keystore was reset or restored from backup
                DeleteCredentials();
                return null;
            }
        }

        public async Task<bool> HasSavedCredentialsAsync() => await GetSavedCredentialsAsync() is not null;

        public void DeleteCredentials()
        {
            SecureStorage.Default.Remove(UserKey);
            SecureStorage.Default.Remove(PassKey);
        }

        public bool DoesPasswordMatchPolicy(PasswordPolicyType passwordPolicyType, string password, string userNameOrEmail)
        {
            string regularExpression =
                @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*(_|[^\w])).+$";

            switch (passwordPolicyType)
            {
                case PasswordPolicyType.Basic:
                    return password.Length > 7;

                case PasswordPolicyType.Intermediate:
                    return Regex.IsMatch(password, regularExpression);

                case PasswordPolicyType.Advance:
                    return Regex.IsMatch(password, regularExpression)
                        && !password.Contains(
                            userNameOrEmail,
                            StringComparison.OrdinalIgnoreCase);

                default:
                    return false;
            }
        }
    }
}