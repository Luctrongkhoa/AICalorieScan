using CalAI.Core.Interfaces;
using CalAI.Core.Models;
using CalAI.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CalAI.Infrastructure.Repositories;

/// <summary>
/// Provides persistence operations for users.
/// </summary>
/// <param name="dbContext">The application database context.</param>
public sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    /// <inheritdoc />
    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Users.AsNoTracking()
            .FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    /// <summary>
    /// Gets a user by email address.
    /// </summary>
    /// <param name="email">The email address to search for.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The matching user when found; otherwise, null.</returns>
    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await dbContext.Users.AsNoTracking()
            .FirstOrDefaultAsync(user => user.Email == email, cancellationToken);

    /// <inheritdoc />
    public async Task<User> CreateAsync(User entity, CancellationToken cancellationToken = default)
    {
        dbContext.Users.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc />
    public async Task<User> UpdateAsync(User entity, CancellationToken cancellationToken = default)
    {
        dbContext.Users.Update(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(User entity, CancellationToken cancellationToken = default)
    {
        dbContext.Users.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
