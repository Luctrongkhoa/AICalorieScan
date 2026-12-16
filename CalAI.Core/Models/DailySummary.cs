namespace CalAI.Core.Models;

/// <summary>
/// Represents the aggregate nutrition totals for a user on a specific day.
/// </summary>
/// <param name="Id">The unique identifier for the daily summary.</param>
/// <param name="UserId">The unique identifier of the summarized user.</param>
/// <param name="Date">The calendar date represented by the summary.</param>
/// <param name="TotalCalories">The total logged calories for the day.</param>
/// <param name="TotalProtein">The total logged protein in grams for the day.</param>
/// <param name="TotalCarbs">The total logged carbohydrates in grams for the day.</param>
/// <param name="TotalFat">The total logged fat in grams for the day.</param>
/// <param name="GoalCalories">The user's calorie target for the day.</param>
/// <param name="IsGoalMet">Whether the daily calorie goal was met.</param>
public sealed record DailySummary(
    Guid Id,
    Guid UserId,
    DateOnly Date,
    float TotalCalories,
    float TotalProtein,
    float TotalCarbs,
    float TotalFat,
    float GoalCalories,
    bool IsGoalMet);
