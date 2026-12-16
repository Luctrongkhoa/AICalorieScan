using CalAI.Core.Interfaces;
using CalAI.Core.Models;
using CalAI.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CalAI.Infrastructure.Repositories;

/// <summary>
/// Provides persistence operations for food logs.
/// </summary>
/// <param name="dbContext">The application database context.</param>
public sealed class FoodLogRepository(AppDbContext dbContext) : IFoodLogRepository
{
    /// <inheritdoc />
    public async Task<FoodLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.FoodLogs.AsNoTracking()
            .FirstOrDefaultAsync(foodLog => foodLog.Id == id, cancellationToken);

    /// <summary>
    /// Gets all food logs for a user on a specific calendar date.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="date">The calendar date to query.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The food logs for the requested user and date.</returns>
    public async Task<IReadOnlyList<FoodLog>> GetByUserAndDateAsync(
        Guid userId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.FoodLogs.AsNoTracking()
            .Where(foodLog => foodLog.UserId == userId && EF.Property<DateOnly>(foodLog, "Date") == date)
            .OrderBy(foodLog => foodLog.LoggedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Gets all food logs for a user in the seven-day period starting at the supplied date.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="weekStart">The first calendar date of the requested week.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The food logs for the requested user and week.</returns>
    public async Task<IReadOnlyList<FoodLog>> GetByUserAndWeekAsync(
        Guid userId,
        DateOnly weekStart,
        CancellationToken cancellationToken = default)
    {
        var weekEnd = weekStart.AddDays(7);

        return await dbContext.FoodLogs.AsNoTracking()
            .Where(foodLog =>
                foodLog.UserId == userId
                && EF.Property<DateOnly>(foodLog, "Date") >= weekStart
                && EF.Property<DateOnly>(foodLog, "Date") < weekEnd)
            .OrderBy(foodLog => foodLog.LoggedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<FoodLog> CreateAsync(FoodLog entity, CancellationToken cancellationToken = default)
    {
        dbContext.FoodLogs.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc />
    public async Task<FoodLog> UpdateAsync(FoodLog entity, CancellationToken cancellationToken = default)
    {
        dbContext.FoodLogs.Update(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(FoodLog entity, CancellationToken cancellationToken = default)
    {
        dbContext.FoodLogs.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
