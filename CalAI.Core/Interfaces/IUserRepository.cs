using CalAI.Core.Models;

namespace CalAI.Core.Interfaces;

/// <summary>
/// Defines persistence operations for users.
/// </summary>
public interface IUserRepository : IRepository<User>
{
    /// <summary>
    /// Gets a user by email address.
    /// </summary>
    /// <param name="email">The email address to search for.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The matching user when found; otherwise, null.</returns>
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
}
