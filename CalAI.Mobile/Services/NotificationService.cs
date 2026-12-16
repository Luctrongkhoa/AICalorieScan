using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using Plugin.LocalNotification;

namespace CalAI.Mobile.Services;

public sealed class NotificationService : INotificationService
{
    public async Task ScheduleDailyMealRemindersAsync()
    {
        await LocalNotificationCenter.Current.RequestNotificationPermission();

        await ScheduleDailyAsync(
            800,
            new TimeSpan(8, 0, 0),
            "Good morning! Log your breakfast 🍳");
        await ScheduleDailyAsync(
            1230,
            new TimeSpan(12, 30, 0),
            "Time for lunch — track it now 🥗");
        await ScheduleDailyAsync(
            2000,
            new TimeSpan(20, 0, 0),
            "Don't forget your evening meal log 🌙");
    }

    public async Task NotifyCalorieGoalReachedAsync()
    {
        TryPerformHapticFeedback(HapticFeedbackType.LongPress);

        await Toast
            .Make("⚠️ You've reached your calorie goal for today", ToastDuration.Short, 14)
            .Show();
    }

    public async Task NotifyRemainingCaloriesAsync(float remainingCalories, float consumedCalories, float goalCalories)
    {
        TryPerformHapticFeedback(HapticFeedbackType.Click);

        var message = goalCalories <= 0
            ? $"Đã lưu thông tin món ăn. Hôm nay bạn đã tiêu thụ khoảng {consumedCalories:0} kcal."
            : remainingCalories > 0
                ? $"Đã lưu thông tin món ăn. Bạn còn khoảng {remainingCalories:0} kcal có thể tiêu thụ hôm nay."
                : $"Đã lưu thông tin món ăn. Bạn đã vượt mục tiêu khoảng {Math.Abs(remainingCalories):0} kcal hôm nay.";

        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var page = Application.Current?.Windows.FirstOrDefault()?.Page;
            if (page is not null)
            {
                await page.DisplayAlert("CalAI", message, "OK");
            }
            else
            {
                await Toast.Make(message, ToastDuration.Short, 14).Show();
            }
        });
    }

    private static void TryPerformHapticFeedback(HapticFeedbackType feedbackType)
    {
        try
        {
            HapticFeedback.Default.Perform(feedbackType);
        }
        catch (FeatureNotSupportedException)
        {
        }
        catch (FeatureNotEnabledException)
        {
        }
        catch (PermissionException)
        {
        }
    }

    private static Task ScheduleDailyAsync(int id, TimeSpan time, string description)
    {
        var notifyTime = DateTime.Today.Add(time);
        if (notifyTime <= DateTime.Now)
        {
            notifyTime = notifyTime.AddDays(1);
        }

        var request = new NotificationRequest
        {
            NotificationId = id,
            Title = "CalAI",
            Description = description,
            Schedule = new NotificationRequestSchedule
            {
                NotifyTime = notifyTime,
                RepeatType = NotificationRepeat.Daily
            }
        };

        return LocalNotificationCenter.Current.Show(request);
    }
}
