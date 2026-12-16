using CalAI.Core.Models;

namespace CalAI.Mobile.Services;

public interface INutritionApiService
{
    Task<NutritionGoal?> GetGoalAsync(CancellationToken cancellationToken = default);

    Task<NutritionGoal?> SetGoalAsync(CancellationToken cancellationToken = default);
}
