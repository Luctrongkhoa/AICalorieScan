namespace CalAI.Core.Models;

/// <summary>
/// Represents a user's current daily nutrition targets.
/// </summary>
/// <param name="Id">The unique identifier for the nutrition goal.</param>
/// <param name="UserId">The unique identifier of the user who owns the goal.</param>
/// <param name="DailyCalorieTarget">The target daily calorie intake.</param>
/// <param name="ProteinTargetG">The target daily protein intake in grams.</param>
/// <param name="CarbTargetG">The target daily carbohydrate intake in grams.</param>
/// <param name="FatTargetG">The target daily fat intake in grams.</param>
/// <param name="UpdatedAt">The UTC date and time when the goal was last updated.</param>
public sealed record NutritionGoal(
    Guid Id,
    Guid UserId,
    float DailyCalorieTarget,
    float ProteinTargetG,
    float CarbTargetG,
    float FatTargetG,
    DateTime UpdatedAt);
