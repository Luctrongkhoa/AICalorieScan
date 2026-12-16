using CalAI.Core.DTOs;
using CalAI.Core.Models;

namespace CalAI.Mobile.Services;

public interface IFoodApiService
{
    Task<FoodScanResponse?> ScanAsync(FoodScanRequest request, CancellationToken cancellationToken = default);

    Task<DailyLogResponse?> GetDailyLogsAsync(DateOnly date, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DailySummary>?> GetWeeklyLogsAsync(DateOnly weekStart, CancellationToken cancellationToken = default);

    Task DeleteLogAsync(Guid id, CancellationToken cancellationToken = default);
}
