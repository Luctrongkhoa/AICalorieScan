using System.Security.Claims;

namespace CalAI.API.Services;

/// <summary>
/// Reads authenticated user information from the current HTTP context.
/// </summary>
/// <param name="httpContextAccessor">The HTTP context accessor.</param>
public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    /// Gets the authenticated user's identifier.
    /// </summary>
    /// <returns>The current user's unique identifier.</returns>
    /// <exception cref="UnauthorizedAccessException">Thrown when the user id claim is missing or invalid.</exception>
    public Guid GetUserId()
    {
        var value = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new UnauthorizedAccessException("Authenticated user id is missing.");
    }
}
