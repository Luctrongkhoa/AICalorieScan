using CalAI.Core.DTOs;
using CalAI.Mobile.ViewModels;

namespace CalAI.Mobile.Services;

public sealed class AuthService(IAuthApiService authApiService, IAccessTokenStore tokenStore) : IAuthService
{
    public bool IsLoggedIn
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(tokenStore.AccessToken))
            {
                return true;
            }

            try
            {
                var token = SecureStorage.Default
                    .GetAsync(AccessTokenStore.AccessTokenKey)
                    .GetAwaiter()
                    .GetResult();
                tokenStore.AccessToken = token;
                return !string.IsNullOrWhiteSpace(token);
            }
            catch
            {
                return false;
            }
        }
    }

    public async Task<AuthResponse?> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var response = await authApiService.LoginAsync(new LoginRequest(email, password), cancellationToken);
        await tokenStore.SetTokenAsync(response?.Token);
        return response;
    }

    public async Task<AuthResponse?> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = await authApiService.RegisterAsync(request, cancellationToken);
        await tokenStore.SetTokenAsync(response?.Token);
        return response;
    }

    public void Logout()
    {
        tokenStore.Clear();
        SecureStorage.Default.Remove(OnboardingViewModel.OnboardingCompleteKey);
    }
}
