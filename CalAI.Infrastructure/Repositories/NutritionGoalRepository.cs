using CalAI.Core.Interfaces;
using CalAI.Core.Models;
using CalAI.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CalAI.Infrastructure.Repositories;

/// <summary>
/// Provides persistence operations for nutrition goals.
/// </summary>
/// <param name="dbContext">The application database context.</param>
public sealed class NutritionGoalRepository(AppDbContext dbContext) : INutritionGoalRepository
{
    /// <inheritdoc />
    public async Task<NutritionGoal?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.NutritionGoals.AsNoTracking()
            .FirstOrDefaultAsync(goal => goal.Id == id, cancellationToken);

    /// <summary>
    /// Gets a user's nutrition goal.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The nutrition goal when found; otherwise, null.</returns>
    public async Task<NutritionGoal?> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.NutritionGoals.AsNoTracking()
            .FirstOrDefaultAsync(goal => goal.UserId == userId, cancellationToken);

    /// <summary>
    /// Creates or updates a user's nutrition goal.
    /// </summary>
    /// <param name="goal">The nutrition goal to upsert.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The persisted nutrition goal.</returns>
    public async Task<NutritionGoal> UpsertAsync(NutritionGoal goal, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.NutritionGoals
            .FirstOrDefaultAsync(item => item.UserId == goal.UserId, cancellationToken);

        if (existing is null)
        {
            dbContext.NutritionGoals.Add(goal);
            await dbContext.SaveChangesAsync(cancellationToken);
            return goal;
        }

        var updated = goal with { Id = existing.Id };
        dbContext.Entry(existing).CurrentValues.SetValues(updated);
        await dbContext.SaveChangesAsync(cancellationToken);

        return updated;
    }

    /// <inheritdoc />
    public async Task<NutritionGoal> CreateAsync(NutritionGoal entity, CancellationToken cancellationToken = default)
    {
        dbContext.NutritionGoals.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc />
    public async Task<NutritionGoal> UpdateAsync(NutritionGoal entity, CancellationToken cancellationToken = default)
    {
        dbContext.NutritionGoals.Update(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(NutritionGoal entity, CancellationToken cancellationToken = default)
    {
        dbContext.NutritionGoals.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
