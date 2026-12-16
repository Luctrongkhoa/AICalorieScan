namespace CalAI.Core.DTOs;

/// <summary>
/// Represents whether an email address can be used for registration.
/// </summary>
/// <param name="IsAvailable">Whether the email address is available.</param>
public sealed record EmailAvailabilityResponse(bool IsAvailable);
