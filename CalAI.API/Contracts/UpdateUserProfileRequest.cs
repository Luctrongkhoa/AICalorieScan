using CalAI.Core.Models;

namespace CalAI.API.Contracts;

/// <summary>
/// Represents editable user profile fields.
/// </summary>
public sealed record UpdateUserProfileRequest(
    float HeightCm,
    float WeightKg,
    ActivityLevel ActivityLevel,
    GoalType GoalType);
