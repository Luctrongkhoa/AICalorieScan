using CalAI.Core.DTOs;
using CalAI.Core.Models;

namespace CalAI.Mobile.Services;

public sealed class FoodApiService(IApiService apiService) : IFoodApiService
{
    public Task<FoodScanResponse?> ScanAsync(FoodScanRequest request, CancellationToken cancellationToken = default) =>
        apiService.PostAsync<FoodScanRequest, FoodScanResponse>("api/food/scan", request, cancellationToken);

    public Task<DailyLogResponse?> GetDailyLogsAsync(DateOnly date, CancellationToken cancellationToken = default) =>
        apiService.GetAsync<DailyLogResponse>($"api/food/logs/daily?date={date:yyyy-MM-dd}", cancellationToken);

    public Task<IReadOnlyList<DailySummary>?> GetWeeklyLogsAsync(DateOnly weekStart, CancellationToken cancellationToken = default) =>
        apiService.GetAsync<IReadOnlyList<DailySummary>>($"api/food/logs/weekly?weekStart={weekStart:yyyy-MM-dd}", cancellationToken);

    public Task DeleteLogAsync(Guid id, CancellationToken cancellationToken = default) =>
        apiService.DeleteAsync($"api/food/logs/{id}", cancellationToken);
}
