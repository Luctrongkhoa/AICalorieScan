using CalAI.Core.Models;

namespace CalAI.Core.Interfaces;

/// <summary>
/// Defines persistence operations for nutrition goals.
/// </summary>
public interface INutritionGoalRepository : IRepository<NutritionGoal>
{
    /// <summary>
    /// Gets a user's nutrition goal.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The nutrition goal when found; otherwise, null.</returns>
    Task<NutritionGoal?> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates or updates a user's nutrition goal.
    /// </summary>
    /// <param name="goal">The nutrition goal to upsert.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The persisted nutrition goal.</returns>
    Task<NutritionGoal> UpsertAsync(NutritionGoal goal, CancellationToken cancellationToken = default);
}
