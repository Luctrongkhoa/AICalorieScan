namespace CalAI.Core.DTOs;

/// <summary>
/// Represents the credentials required to authenticate a user.
/// </summary>
/// <param name="Email">The user's email address.</param>
/// <param name="Password">The user's plain-text password.</param>
public sealed record LoginRequest(string Email, string Password);
