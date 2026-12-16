using CalAI.Core.Models;

namespace CalAI.API.Contracts;

/// <summary>
/// Represents the authenticated user's profile.
/// </summary>
public sealed record UserProfileResponse(
    Guid Id,
    string Email,
    string Name,
    DateOnly BirthDate,
    Gender Gender,
    float HeightCm,
    float WeightKg,
    ActivityLevel ActivityLevel,
    GoalType GoalType,
    DateTime CreatedAt);
