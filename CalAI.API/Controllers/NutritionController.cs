using CalAI.API.Contracts;
using CalAI.API.Services;
using CalAI.Core.Interfaces;
using CalAI.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CalAI.API.Controllers;

/// <summary>
/// Provides nutrition goal endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/nutrition")]
public sealed class NutritionController(
    CurrentUserService currentUser,
    IUserRepository userRepository,
    INutritionGoalRepository nutritionGoalRepository,
    NutritionCalculator nutritionCalculator) : ControllerBase
{
    /// <summary>
    /// Calculates and saves the authenticated user's nutrition goal.
    /// </summary>
    [HttpPost("goals")]
    public async Task<ActionResult<NutritionGoal>> SetGoal(CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(cancellationToken);
        var goal = nutritionCalculator.CalculateGoal(user);
        var saved = await nutritionGoalRepository.UpsertAsync(goal, cancellationToken);

        return Ok(saved);
    }

    /// <summary>
    /// Gets the authenticated user's current nutrition goal.
    /// </summary>
    [HttpGet("goals")]
    public async Task<ActionResult<NutritionGoal>> GetGoal(CancellationToken cancellationToken)
    {
        var userId = currentUser.GetUserId();
        var goal = await nutritionGoalRepository.GetByUserAsync(userId, cancellationToken);

        return goal is null
            ? NotFound(new ErrorResponse("Nutrition goal was not found."))
            : Ok(goal);
    }

    private async Task<User> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.GetUserId();
        return await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("Authenticated user was not found.");
    }
}
