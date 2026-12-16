using CalAI.Core.Models;

namespace CalAI.API.Services;

/// <summary>
/// Calculates nutrition targets from user profile data.
/// </summary>
public sealed class NutritionCalculator
{
    /// <summary>
    /// Calculates a complete daily nutrition goal from a user profile.
    /// </summary>
    /// <param name="user">The user profile.</param>
    /// <returns>The calculated nutrition goal.</returns>
    public NutritionGoal CalculateGoal(User user)
    {
        var calories = CalculateDailyCalories(user);
        var protein = user.GoalType == GoalType.GainMuscle ? user.WeightKg * 2.0f : user.WeightKg * 1.6f;
        var fatCalories = calories * 0.25f;
        var fat = fatCalories / 9f;
        var carbCalories = Math.Max(0, calories - (protein * 4f) - fatCalories);
        var carbs = carbCalories / 4f;

        return new NutritionGoal(
            Guid.NewGuid(),
            user.Id,
            calories,
            protein,
            carbs,
            fat,
            DateTime.UtcNow);
    }

    /// <summary>
    /// Calculates a daily calorie target using the Mifflin-St Jeor equation.
    /// </summary>
    /// <param name="user">The user profile.</param>
    /// <returns>The adjusted daily calorie target.</returns>
    public float CalculateDailyCalories(User user)
    {
        var age = CalculateAge(user.BirthDate, DateOnly.FromDateTime(DateTime.UtcNow));
        var genderAdjustment = user.Gender switch
        {
            Gender.Male => 5f,
            Gender.Female => -161f,
            _ => -78f
        };
        var bmr = (10f * user.WeightKg) + (6.25f * user.HeightCm) - (5f * age) + genderAdjustment;
        var maintenance = bmr * GetActivityMultiplier(user.ActivityLevel);

        return user.GoalType switch
        {
            GoalType.LoseWeight => maintenance - 500f,
            GoalType.GainMuscle => maintenance + 300f,
            _ => maintenance
        };
    }

    private static int CalculateAge(DateOnly birthDate, DateOnly today)
    {
        var age = today.Year - birthDate.Year;

        if (birthDate > today.AddYears(-age))
        {
            age--;
        }

        return Math.Max(0, age);
    }

    private static float GetActivityMultiplier(ActivityLevel activityLevel) =>
        activityLevel switch
        {
            ActivityLevel.Sedentary => 1.2f,
            ActivityLevel.Light => 1.375f,
            ActivityLevel.Moderate => 1.55f,
            ActivityLevel.Active => 1.725f,
            ActivityLevel.VeryActive => 1.9f,
            _ => 1.2f
        };
}
