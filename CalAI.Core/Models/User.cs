namespace CalAI.Core.Models;

/// <summary>
/// Represents an application user and their baseline profile settings for nutrition planning.
/// </summary>
/// <param name="Id">The unique identifier for the user.</param>
/// <param name="Email">The user's email address.</param>
/// <param name="PasswordHash">The hashed password used for authentication.</param>
/// <param name="Name">The user's display name.</param>
/// <param name="BirthDate">The user's date of birth.</param>
/// <param name="Gender">The user's gender.</param>
/// <param name="HeightCm">The user's height in centimeters.</param>
/// <param name="WeightKg">The user's weight in kilograms.</param>
/// <param name="ActivityLevel">The user's usual activity level.</param>
/// <param name="GoalType">The user's current nutrition goal.</param>
/// <param name="CreatedAt">The UTC date and time when the user was created.</param>
/// Guid (Globally Unique Identifier): kiểu dữ liệu unique mà global
public sealed record User(
    Guid Id,
    string Email,
    string PasswordHash,
    string Name,
    DateOnly BirthDate,
    Gender Gender,
    float HeightCm,
    float WeightKg,
    ActivityLevel ActivityLevel,
    GoalType GoalType,
    DateTime CreatedAt);

/// <summary>
/// Defines supported gender values for a user profile.
/// </summary>
public enum Gender
{
    /// <summary>
    /// Male.
    /// </summary>
    Male,

    /// <summary>
    /// Female.
    /// </summary>
    Female,

    /// <summary>
    /// Other or unspecified gender identity.
    /// </summary>
    Other
}

/// <summary>
/// Defines the user's typical activity level for calorie estimation.
/// </summary>
public enum ActivityLevel
{
    /// <summary>
    /// Little or no regular exercise.
    /// </summary>
    Sedentary,

    /// <summary>
    /// Light exercise or activity.
    /// </summary>
    Light,

    /// <summary>
    /// Moderate exercise or activity.
    /// </summary>
    Moderate,

    /// <summary>
    /// High exercise or activity.
    /// </summary>
    Active,

    /// <summary>
    /// Very high exercise or activity.
    /// </summary>
    VeryActive
}

/// <summary>
/// Defines the user's nutrition objective.
/// </summary>
public enum GoalType
{
    /// <summary>
    /// Reduce body weight.
    /// </summary>
    LoseWeight,

    /// <summary>
    /// Maintain current body weight.
    /// </summary>
    Maintain,

    /// <summary>
    /// Gain muscle mass.
    /// </summary>
    GainMuscle
}
