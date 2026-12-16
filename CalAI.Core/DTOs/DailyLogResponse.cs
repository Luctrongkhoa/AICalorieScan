using CalAI.Core.Models;

namespace CalAI.Core.DTOs;

/// <summary>
/// Represents a user's food logs and nutrition summary for a single date.
/// </summary>
/// <param name="Date">The calendar date represented by the response.</param>
/// <param name="FoodLogs">The food log entries for the date.</param>
/// <param name="DailySummary">The aggregate nutrition summary for the date.</param>
public sealed record DailyLogResponse(
    DateOnly Date,
    IReadOnlyList<FoodLog> FoodLogs,
    DailySummary DailySummary);
