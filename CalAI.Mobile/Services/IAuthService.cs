using CalAI.Core.DTOs;

namespace CalAI.Mobile.Services;

public interface IAuthService
{
    bool IsLoggedIn { get; }

    Task<AuthResponse?> LoginAsync(string email, string password, CancellationToken cancellationToken = default);

    Task<AuthResponse?> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    void Logout();
}
