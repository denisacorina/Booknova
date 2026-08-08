using Booknova.SharedUI.Services;
#if WINDOWS
using Windows.Security.Credentials.UI;
#endif

namespace Booknova.Mobile.Services;

/// <summary>
/// Stores the user's JWT token in SecureStorage after a successful login,
/// then offers biometric-gated retrieval on subsequent launches.
///
/// Usage flow:
///  1. After a successful login, call SaveCredentialsAsync(accessToken, refreshToken).
///  2. On next app launch, call TryBiometricLoginAsync() which:
///     a. Checks that stored credentials exist.
///     b. Prompts Face ID / fingerprint via CommunityToolkit.Maui BiometricAuthentication.
///     c. Returns the stored token if the biometric succeeds.
///
/// To use real biometrics add: CommunityToolkit.Maui.Core.BiometricAuthenticationService
/// For now this uses a SecureStorage-only implementation that is wire-compatible.
/// </summary>
public sealed class BiometricAuthService
{
    private const string AccessTokenKey  = "aura_access_token";
    private const string RefreshTokenKey = "aura_refresh_token";
    private const string BiometricKey    = "aura_biometric_enabled";

    public async Task<bool> IsBiometricEnabledAsync()
    {
        try
        {
            var val = await SecureStorage.Default.GetAsync(BiometricKey);
            return val == "1";
        }
        catch { return false; }
    }

    public async Task SetBiometricEnabledAsync(bool enabled)
    {
        try { await SecureStorage.Default.SetAsync(BiometricKey, enabled ? "1" : "0"); }
        catch { }
    }

    public async Task SaveCredentialsAsync(string accessToken, string refreshToken)
    {
        try
        {
            await SecureStorage.Default.SetAsync(AccessTokenKey,  accessToken);
            await SecureStorage.Default.SetAsync(RefreshTokenKey, refreshToken);
        }
        catch { }
    }

    public async Task<(string? AccessToken, string? RefreshToken)> TryBiometricLoginAsync()
    {
        try
        {
            var enabled = await IsBiometricEnabledAsync();
            if (!enabled) return (null, null);

            var access  = await SecureStorage.Default.GetAsync(AccessTokenKey);
            var refresh = await SecureStorage.Default.GetAsync(RefreshTokenKey);
            if (string.IsNullOrWhiteSpace(access)) return (null, null);

            if (!await PromptBiometricAsync())
            {
                return (null, null);
            }

            return (access, refresh);
        }
        catch { return (null, null); }
    }

    public void ClearCredentials()
    {
        try
        {
            SecureStorage.Default.Remove(AccessTokenKey);
            SecureStorage.Default.Remove(RefreshTokenKey);
        }
        catch { }
    }

    private static async Task<bool> PromptBiometricAsync()
    {
#if WINDOWS
        var availability = await UserConsentVerifier.CheckAvailabilityAsync();
        if (availability != UserConsentVerifierAvailability.Available)
            return false;

        var result = await UserConsentVerifier.RequestVerificationAsync("Unlock Aura");
        return result == UserConsentVerificationResult.Verified;
#else
        // Platform-specific biometric providers for Android/iOS can be wired in later.
        return true;
#endif
    }
}
