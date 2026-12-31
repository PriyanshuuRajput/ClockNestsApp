using Plugin.Maui.Biometric;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClockNestsApp.Services.Account
{
    public class BiometricService
    {
        private readonly Security _security;
        private (string User, string Hash)? _session;

        public BiometricService(Security security) => _security = security;

        public bool CanEnable => _session is not null;

        public static async Task<bool> IsAvailableAsync() => await BiometricAuthenticationService.Default.GetAuthenticationStatusAsync() == BiometricHwStatus.Success;

        public Task<bool> IsEnabledAsync() => _security.HasSavedCredentialsAsync();

        public async Task OnSignedInAsync(string username, string hash)
        {
            _session = (username, hash);

            var saved = await _security.GetSavedCredentialsAsync();
            if (saved is not null && !string.Equals(saved.Value.User, username, StringComparison.OrdinalIgnoreCase))
                _security.DeleteCredentials();
        }

        public async Task<bool> ShouldOfferAsync() =>
            _session is { } s
            && !Preferences.Default.Get(AskedKey(s.User), false)
            && !await IsEnabledAsync()
            && await IsAvailableAsync();

        public void MarkAsked()
        {
            if (_session is { } s) Preferences.Default.Set(AskedKey(s.User), true);
        }

        public async Task<bool> EnableAsync()
        {
            if (_session is not { } s) return false;

            var result = await BiometricAuthenticationService.Default.AuthenticateAsync(new AuthenticationRequest
            {
                Title = "Enable biometric sign-in",
                Subtitle = "Verify your identity",
                NegativeText = "Cancel",
                AllowPasswordAuth = false,
                AuthStrength = AuthenticatorStrength.Strong
            }, CancellationToken.None);

            if (result.Status != BiometricResponseStatus.Success) return false;

            await _security.SaveCredentialsAsync(s.User, s.Hash);
            return true;
        }

        public void Disable() => _security.DeleteCredentials();

        public void ClearSession() => _session = null;

        private static string AskedKey(string user) => $"biometric_asked_{user.ToLowerInvariant()}";
    }
}