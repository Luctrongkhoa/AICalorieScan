using CalAI.Core.Models;

namespace CalAI.Mobile.Models;

public sealed record UpdateUserProfileRequest(
    float HeightCm,
    float WeightKg,
    ActivityLevel ActivityLevel,
    GoalType GoalType);
