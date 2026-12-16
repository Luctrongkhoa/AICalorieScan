using CalAI.Core.Models;

namespace CalAI.Mobile.Models;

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
