using CalAI.Core.Models;

namespace CalAI.Core.Interfaces;

/// <summary>
/// Defines persistence operations for food logs.
/// </summary>
public interface IFoodLogRepository : IRepository<FoodLog>
{
    /// <summary>
    /// Gets all food logs for a user on a specific calendar date.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="date">The calendar date to query.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The food logs for the requested user and date.</returns>
    Task<IReadOnlyList<FoodLog>> GetByUserAndDateAsync(
        Guid userId,
        DateOnly date,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all food logs for a user in the seven-day period starting at the supplied date.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="weekStart">The first calendar date of the requested week.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The food logs for the requested user and week.</returns>
    Task<IReadOnlyList<FoodLog>> GetByUserAndWeekAsync(
        Guid userId,
        DateOnly weekStart,
        CancellationToken cancellationToken = default);
}
