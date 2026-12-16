using CalAI.Core.DTOs;

namespace CalAI.Mobile.Services;

public interface IAuthApiService
{
    Task<bool> IsEmailAvailableAsync(string email, CancellationToken cancellationToken = default);

    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<AuthResponse?> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
}
