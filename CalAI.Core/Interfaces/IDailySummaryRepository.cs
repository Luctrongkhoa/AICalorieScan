using CalAI.Core.Models;

namespace CalAI.Core.Interfaces;

/// <summary>
/// Defines persistence operations for daily summaries.
/// </summary>
public interface IDailySummaryRepository : IRepository<DailySummary>
{
    /// <summary>
    /// Gets a daily summary for a user and date.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="date">The calendar date of the summary.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The matching summary when found; otherwise, null.</returns>
    Task<DailySummary?> GetByUserAndDateAsync(
        Guid userId,
        DateOnly date,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets summaries for a user in a date range.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="startDate">The inclusive start date.</param>
    /// <param name="endDate">The exclusive end date.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The summaries in the requested date range.</returns>
    Task<IReadOnlyList<DailySummary>> GetByUserAndDateRangeAsync(
        Guid userId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an existing daily summary or creates an empty one for the requested date.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="date">The calendar date of the summary.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The existing or newly created daily summary.</returns>
    Task<DailySummary> GetOrCreateAsync(
        Guid userId,
        DateOnly date,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates or updates a daily summary.
    /// </summary>
    /// <param name="summary">The daily summary to upsert.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The persisted daily summary.</returns>
    Task<DailySummary> UpsertAsync(DailySummary summary, CancellationToken cancellationToken = default);
}
