using CalAI.Core.DTOs;

namespace CalAI.Mobile.Services;

public sealed class AuthApiService(IApiService apiService, IAccessTokenStore tokenStore) : IAuthApiService
{
    public async Task<bool> IsEmailAvailableAsync(string email, CancellationToken cancellationToken = default)
    {
        var encodedEmail = Uri.EscapeDataString(email.Trim());
        var response = await apiService.GetAsync<EmailAvailabilityResponse>(
            $"api/auth/email-availability?email={encodedEmail}",
            cancellationToken);

        return response?.IsAvailable == true;
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var authResponse = await apiService.PostAsync<LoginRequest, AuthResponse>("api/auth/login", request, cancellationToken);
        await tokenStore.SetTokenAsync(authResponse?.Token);
        return authResponse;
    }

    public async Task<AuthResponse?> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var authResponse = await apiService.PostAsync<RegisterRequest, AuthResponse>("api/auth/register", request, cancellationToken);
        await tokenStore.SetTokenAsync(authResponse?.Token);
        return authResponse;
    }
}
