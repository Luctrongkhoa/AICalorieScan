using CalAI.Core.Models;

namespace CalAI.Core.DTOs;

/// <summary>
/// Represents the data required to register a new user account.
/// </summary>
/// <param name="Email">The user's email address.</param>
/// <param name="Password">The user's plain-text password before hashing.</param>
/// <param name="Name">The user's display name.</param>
/// <param name="BirthDate">The user's date of birth.</param>
/// <param name="Gender">The user's gender.</param>
/// <param name="HeightCm">The user's height in centimeters.</param>
/// <param name="WeightKg">The user's weight in kilograms.</param>
/// <param name="ActivityLevel">The user's usual activity level.</param>
/// <param name="GoalType">The user's current nutrition goal.</param>
public sealed record RegisterRequest(
    string Email,
    string Password,
    string Name,
    DateOnly BirthDate,
    Gender Gender,
    float HeightCm,
    float WeightKg,
    ActivityLevel ActivityLevel,
    GoalType GoalType);
