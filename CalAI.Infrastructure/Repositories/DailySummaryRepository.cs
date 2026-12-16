using CalAI.Core.Interfaces;
using CalAI.Core.Models;
using CalAI.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CalAI.Infrastructure.Repositories;

/// <summary>
/// Provides persistence operations for daily summaries.
/// </summary>
/// <param name="dbContext">The application database context.</param>
public sealed class DailySummaryRepository(AppDbContext dbContext) : IDailySummaryRepository
{
    /// <inheritdoc />
    public async Task<DailySummary?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.DailySummaries.AsNoTracking()
            .FirstOrDefaultAsync(summary => summary.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<DailySummary?> GetByUserAndDateAsync(
        Guid userId,
        DateOnly date,
        CancellationToken cancellationToken = default) =>
        await dbContext.DailySummaries.AsNoTracking()
            .FirstOrDefaultAsync(summary => summary.UserId == userId && summary.Date == date, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<DailySummary>> GetByUserAndDateRangeAsync(
        Guid userId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default) =>
        await dbContext.DailySummaries.AsNoTracking()
            .Where(summary => summary.UserId == userId && summary.Date >= startDate && summary.Date < endDate)
            .OrderBy(summary => summary.Date)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Gets an existing daily summary or creates an empty one for the requested date.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="date">The calendar date of the summary.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The existing or newly created daily summary.</returns>
    public async Task<DailySummary> GetOrCreateAsync(
        Guid userId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var summary = await dbContext.DailySummaries
            .FirstOrDefaultAsync(item => item.UserId == userId && item.Date == date, cancellationToken);

        if (summary is not null)
        {
            return summary;
        }

        summary = new DailySummary(Guid.NewGuid(), userId, date, 0, 0, 0, 0, 0, false);
        dbContext.DailySummaries.Add(summary);
        await dbContext.SaveChangesAsync(cancellationToken);

        return summary;
    }

    /// <summary>
    /// Creates or updates a daily summary.
    /// </summary>
    /// <param name="summary">The daily summary to upsert.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The persisted daily summary.</returns>
    public async Task<DailySummary> UpsertAsync(DailySummary summary, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.DailySummaries
            .FirstOrDefaultAsync(item => item.UserId == summary.UserId && item.Date == summary.Date, cancellationToken);

        if (existing is null)
        {
            dbContext.DailySummaries.Add(summary);
            await dbContext.SaveChangesAsync(cancellationToken);
            return summary;
        }

        var updated = summary with { Id = existing.Id };
        dbContext.Entry(existing).CurrentValues.SetValues(updated);
        await dbContext.SaveChangesAsync(cancellationToken);

        return updated;
    }

    /// <inheritdoc />
    public async Task<DailySummary> CreateAsync(DailySummary entity, CancellationToken cancellationToken = default)
    {
        dbContext.DailySummaries.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc />
    public async Task<DailySummary> UpdateAsync(DailySummary entity, CancellationToken cancellationToken = default)
    {
        dbContext.DailySummaries.Update(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(DailySummary entity, CancellationToken cancellationToken = default)
    {
        dbContext.DailySummaries.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
