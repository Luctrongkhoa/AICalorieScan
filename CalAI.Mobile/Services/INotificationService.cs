namespace CalAI.Mobile.Services;

public interface INotificationService
{
    Task ScheduleDailyMealRemindersAsync();

    Task NotifyCalorieGoalReachedAsync();

    Task NotifyRemainingCaloriesAsync(float remainingCalories, float consumedCalories, float goalCalories);
}
