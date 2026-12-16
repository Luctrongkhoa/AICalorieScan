using CalAI.Core.Models;

namespace CalAI.Mobile.Services;

public sealed class NutritionApiService(IApiService apiService) : INutritionApiService
{
    public Task<NutritionGoal?> GetGoalAsync(CancellationToken cancellationToken = default) =>
        apiService.GetAsync<NutritionGoal>("api/nutrition/goals", cancellationToken);

    public Task<NutritionGoal?> SetGoalAsync(CancellationToken cancellationToken = default) =>
        apiService.PostAsync<object, NutritionGoal>("api/nutrition/goals", new { }, cancellationToken);
}
