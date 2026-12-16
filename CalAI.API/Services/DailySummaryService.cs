using CalAI.Core.Interfaces;
using CalAI.Core.Models;

namespace CalAI.API.Services;

/// <summary>
/// Recalculates daily summaries from food logs and nutrition goals.
/// </summary>
/// <param name="foodLogRepository">The food log repository.</param>
/// <param name="dailySummaryRepository">The daily summary repository.</param>
/// <param name="nutritionGoalRepository">The nutrition goal repository.</param>
public sealed class DailySummaryService(
    IFoodLogRepository foodLogRepository,
    IDailySummaryRepository dailySummaryRepository,
    INutritionGoalRepository nutritionGoalRepository)
{
    /// <summary>
    /// Recalculates and upserts a user's daily summary for the supplied date.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="date">The date to recalculate.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The recalculated summary.</returns>
    public async Task<DailySummary> RecalculateAsync(
        Guid userId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var logs = await foodLogRepository.GetByUserAndDateAsync(userId, date, cancellationToken);
        var goal = await nutritionGoalRepository.GetByUserAsync(userId, cancellationToken);
        var goalCalories = goal?.DailyCalorieTarget ?? 0f;
        var totalCalories = logs.Sum(log => log.TotalCalories);

        var summary = new DailySummary(
            Guid.NewGuid(),
            userId,
            date,
            totalCalories,
            logs.Sum(log => log.ProteinG),
            logs.Sum(log => log.CarbsG),
            logs.Sum(log => log.FatG),
            goalCalories,
            goalCalories > 0 && totalCalories <= goalCalories);

        return await dailySummaryRepository.UpsertAsync(summary, cancellationToken);
    }
}
