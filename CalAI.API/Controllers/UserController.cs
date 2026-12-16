using CalAI.API.Contracts;
using CalAI.API.Services;
using CalAI.Core.Interfaces;
using CalAI.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CalAI.API.Controllers;

/// <summary>
/// Provides authenticated user profile endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/user")]
public sealed class UserController(
    CurrentUserService currentUser,
    IUserRepository userRepository,
    INutritionGoalRepository nutritionGoalRepository,
    NutritionCalculator nutritionCalculator) : ControllerBase
{
    /// <summary>
    /// Gets the authenticated user's profile.
    /// </summary>
    [HttpGet("profile")]
    public async Task<ActionResult<UserProfileResponse>> GetProfile(CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(cancellationToken);
        return Ok(ToProfileResponse(user));
    }

    /// <summary>
    /// Updates the authenticated user's profile and recalculates their nutrition goal.
    /// </summary>
    [HttpPut("profile")]
    public async Task<ActionResult<UserProfileResponse>> UpdateProfile(
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(cancellationToken);
        var updated = user with
        {
            HeightCm = request.HeightCm,
            WeightKg = request.WeightKg,
            ActivityLevel = request.ActivityLevel,
            GoalType = request.GoalType
        };

        await userRepository.UpdateAsync(updated, cancellationToken);
        await nutritionGoalRepository.UpsertAsync(nutritionCalculator.CalculateGoal(updated), cancellationToken);

        return Ok(ToProfileResponse(updated));
    }

    private async Task<User> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.GetUserId();
        return await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("Authenticated user was not found.");
    }

    private static UserProfileResponse ToProfileResponse(User user) =>
        new(
            user.Id,
            user.Email,
            user.Name,
            user.BirthDate,
            user.Gender,
            user.HeightCm,
            user.WeightKg,
            user.ActivityLevel,
            user.GoalType,
            user.CreatedAt);
}
