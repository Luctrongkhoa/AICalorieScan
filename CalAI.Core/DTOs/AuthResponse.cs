namespace CalAI.Core.DTOs;

/// <summary>
/// Represents a successful authentication response with a JWT and basic user information.
/// </summary>
/// <param name="Token">The issued JWT access token.</param>
/// <param name="UserId">The authenticated user's unique identifier.</param>
/// <param name="Email">The authenticated user's email address.</param>
/// <param name="Name">The authenticated user's display name.</param>
public sealed record AuthResponse(
    string Token,
    Guid UserId,
    string Email,
    string Name);
