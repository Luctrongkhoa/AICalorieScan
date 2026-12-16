using System.Net;
using CalAI.API.Contracts;
using CalAI.API.Services;
using CalAI.Core.DTOs;
using CalAI.Core.Interfaces;
using CalAI.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CalAI.API.Controllers;

/// <summary>
/// Provides food scanning and food log endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/food")]
public sealed class FoodController(
    CurrentUserService currentUser,
    FoodScanService foodScanService,
    IFoodLogRepository foodLogRepository,
    IDailySummaryRepository dailySummaryRepository,
    DailySummaryService dailySummaryService) : ControllerBase
{
    /// <summary>
    /// Analyzes a food image and returns estimated nutrition data.
    /// </summary>
    [HttpPost("scan")]
    public async Task<ActionResult<FoodScanResponse>> Scan(
        FoodScanRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await foodScanService.AnalyzeAsync(request, cancellationToken);

            return Ok(response);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new ErrorResponse(ex.Message));
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new ErrorResponse(ex.Message));
        }
    }

    /// <summary>
    /// Creates a food log and updates today's summary.
    /// </summary>
    [HttpPost("log")]
    public async Task<ActionResult<FoodLog>> CreateLog(
        CreateFoodLogRequest request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.GetUserId();
        var now = DateTime.UtcNow;
        var portionGrams = Math.Max(request.PortionGrams, 0);
        var log = new FoodLog(
            Guid.NewGuid(),
            userId,
            request.MealType,
            request.FoodName,
            request.CaloriesPer100g,
            portionGrams,
            request.ProteinG,
            request.CarbsG,
            request.FatG,
            request.ImageUrl,
            now);

        var createdLog = await foodLogRepository.CreateAsync(log, cancellationToken);
        var date = DateOnly.FromDateTime(now);
        await dailySummaryService.RecalculateAsync(userId, date, cancellationToken);

        return Ok(createdLog);
    }

    /// <summary>
    /// Gets the authenticated user's food logs and summary for one date.
    /// </summary>
    [HttpGet("logs/daily")]
    public async Task<ActionResult<DailyLogResponse>> GetDailyLogs(
        [FromQuery] DateOnly date,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.GetUserId();
        var logs = await foodLogRepository.GetByUserAndDateAsync(userId, date, cancellationToken);
        var summary = await dailySummaryRepository.GetByUserAndDateAsync(userId, date, cancellationToken)
            ?? await dailySummaryRepository.GetOrCreateAsync(userId, date, cancellationToken);

        return Ok(new DailyLogResponse(date, logs, summary));
    }

    /// <summary>
    /// Gets the authenticated user's daily summaries for a seven-day period.
    /// </summary>
    [HttpGet("logs/weekly")]
    public async Task<ActionResult<IReadOnlyList<DailySummary>>> GetWeeklyLogs(
        [FromQuery] DateOnly weekStart,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.GetUserId();
        var summaries = await dailySummaryRepository.GetByUserAndDateRangeAsync(
            userId,
            weekStart,
            weekStart.AddDays(7),
            cancellationToken);

        return Ok(summaries);
    }

    /// <summary>
    /// Deletes a food log and recalculates the affected daily summary.
    /// </summary>
    [HttpDelete("logs/{id:guid}")]
    public async Task<IActionResult> DeleteLog(Guid id, CancellationToken cancellationToken)
    {
        var userId = currentUser.GetUserId();
        var log = await foodLogRepository.GetByIdAsync(id, cancellationToken);

        if (log is null)
        {
            return NotFound(new ErrorResponse("Food log was not found."));
        }

        if (log.UserId != userId)
        {
            return Forbid();
        }

        var date = DateOnly.FromDateTime(log.LoggedAt.ToUniversalTime());
        await foodLogRepository.DeleteAsync(log, cancellationToken);
        await dailySummaryService.RecalculateAsync(userId, date, cancellationToken);

        return NoContent();
    }
}

public sealed record CreateFoodLogRequest(
    MealType MealType,
    string FoodName,
    float CaloriesPer100g,
    float PortionGrams,
    float ProteinG,
    float CarbsG,
    float FatG,
    string? ImageUrl);
