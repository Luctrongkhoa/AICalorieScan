using System.Collections.ObjectModel;
using System.Globalization;
using CalAI.Core.Models;
using CalAI.Mobile.Models;
using CalAI.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Graphics;
using System.Diagnostics;

namespace CalAI.Mobile.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly IFoodApiService? foodApiService;
    private readonly INutritionApiService? nutritionApiService;
    private readonly IUserApiService? userApiService;
    private readonly INotificationService? notificationService;
    private bool hasNotifiedGoalReachedToday;

    public HomeViewModel()
        : this(null, null, null, null)
    {
    }

    public HomeViewModel(
        IFoodApiService? foodApiService,
        INutritionApiService? nutritionApiService,
        IUserApiService? userApiService,
        INotificationService? notificationService)
    {
        this.foodApiService = foodApiService;
        this.nutritionApiService = nutritionApiService;
        this.userApiService = userApiService;
        this.notificationService = notificationService;

        selectedDate = DateOnly.FromDateTime(DateTime.Today);
        CurrentDateText = DateTime.Today.ToString("dddd, MMMM d", CultureInfo.CurrentCulture);
        BuildWeekDays(Array.Empty<DailySummary>());
    }

    [ObservableProperty]
    private string greeting = "Good morning";

    [ObservableProperty]
    private string userName = "there";

    [ObservableProperty]
    private string currentDateText;

    [ObservableProperty]
    private float todayCalories;

    [ObservableProperty]
    private float goalCalories;

    [ObservableProperty]
    private float calorieProgress;

    [ObservableProperty]
    private float proteinG;

    [ObservableProperty]
    private float proteinGoalG;

    [ObservableProperty]
    private float carbsG;

    [ObservableProperty]
    private float carbsGoalG;

    [ObservableProperty]
    private float fatG;

    [ObservableProperty]
    private float fatGoalG;

    [ObservableProperty]
    private DateOnly selectedDate;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string? errorMessage;

    public ObservableCollection<FoodLogItemViewModel> TodayLogs { get; } = [];

    public ObservableCollection<MealLogGroupViewModel> MealGroups { get; } = [];

    public ObservableCollection<DayCalendarItemViewModel> WeekDays { get; } = [];

    public float RemainingCalories => Math.Max(GoalCalories - TodayCalories, 0);

    public bool HasLogs => TodayLogs.Count > 0;

    public bool HasNoLogs => !HasLogs;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string CaloriesText => $"{TodayCalories:0}";

    public string GoalCaloriesText => $"/ {GoalCalories:0} kcal";

    public string CaloriesLeftText => $"{RemainingCalories:0}";

    public string RemainingCaloriesText => $"{RemainingCalories:0} kcal remaining";

    public string ProteinText => $"{ProteinG:0}/{ProteinGoalG:0}g";

    public string ProteinLeftText => $"{Math.Max(ProteinGoalG - ProteinG, 0):0}g";

    public string CarbsText => $"{CarbsG:0}/{CarbsGoalG:0}g";

    public string CarbsLeftText => $"{Math.Max(CarbsGoalG - CarbsG, 0):0}g";

    public string FatText => $"{FatG:0}/{FatGoalG:0}g";

    public string FatLeftText => $"{Math.Max(FatGoalG - FatG, 0):0}g";

    public string MealsTitle => SelectedDate == DateOnly.FromDateTime(DateTime.Today)
        ? "Today's Meals"
        : $"{SelectedDate:MMM d} Meals";

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));

    partial void OnTodayCaloriesChanged(float value)
    {
        CalorieProgress = GoalCalories <= 0 ? 0 : Math.Clamp(value / GoalCalories, 0, 1);
        OnPropertyChanged(nameof(RemainingCalories));
        OnPropertyChanged(nameof(CaloriesText));
        OnPropertyChanged(nameof(CaloriesLeftText));
        OnPropertyChanged(nameof(RemainingCaloriesText));
        _ = NotifyGoalReachedIfNeededAsync();
    }

    partial void OnGoalCaloriesChanged(float value)
    {
        CalorieProgress = value <= 0 ? 0 : Math.Clamp(TodayCalories / value, 0, 1);
        OnPropertyChanged(nameof(RemainingCalories));
        OnPropertyChanged(nameof(GoalCaloriesText));
        OnPropertyChanged(nameof(CaloriesLeftText));
        OnPropertyChanged(nameof(RemainingCaloriesText));
        _ = NotifyGoalReachedIfNeededAsync();
    }

    partial void OnProteinGChanged(float value)
    {
        OnPropertyChanged(nameof(ProteinText));
        OnPropertyChanged(nameof(ProteinLeftText));
    }

    partial void OnProteinGoalGChanged(float value)
    {
        OnPropertyChanged(nameof(ProteinText));
        OnPropertyChanged(nameof(ProteinLeftText));
    }

    partial void OnCarbsGChanged(float value)
    {
        OnPropertyChanged(nameof(CarbsText));
        OnPropertyChanged(nameof(CarbsLeftText));
    }

    partial void OnCarbsGoalGChanged(float value)
    {
        OnPropertyChanged(nameof(CarbsText));
        OnPropertyChanged(nameof(CarbsLeftText));
    }

    partial void OnFatGChanged(float value)
    {
        OnPropertyChanged(nameof(FatText));
        OnPropertyChanged(nameof(FatLeftText));
    }

    partial void OnFatGoalGChanged(float value)
    {
        OnPropertyChanged(nameof(FatText));
        OnPropertyChanged(nameof(FatLeftText));
    }

    partial void OnSelectedDateChanged(DateOnly value) => OnPropertyChanged(nameof(MealsTitle));

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (foodApiService is null)
        {
            return;
        }

        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = null;

            var weekStart = GetWeekStart(SelectedDate);
            var dailyTask = foodApiService.GetDailyLogsAsync(SelectedDate);
            var weeklyTask = foodApiService.GetWeeklyLogsAsync(weekStart);
            var goalTask = nutritionApiService?.GetGoalAsync() ?? Task.FromResult<NutritionGoal?>(null);
            var profileTask = userApiService?.GetProfileAsync() ?? Task.FromResult<UserProfileResponse?>(null);

            await Task.WhenAll(dailyTask, weeklyTask, goalTask, profileTask);

            var daily = await dailyTask;
            var weekly = await weeklyTask ?? Array.Empty<DailySummary>();
            var goal = await goalTask;
            var profile = await profileTask;

            if (profile is not null)
            {
                UserName = profile.Name;
            }

            ApplyGoal(goal, daily?.DailySummary);
            ApplyDailyLog(daily);
            BuildWeekDays(weekly);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task DeleteLogAsync(Guid logId)
    {
        if (foodApiService is null || logId == Guid.Empty)
        {
            return;
        }

        await foodApiService.DeleteLogAsync(logId);
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task SelectDayAsync(DateOnly date)
    {
        if (date == SelectedDate)
        {
            return;
        }

        SelectedDate = date;
        await RefreshAsync();
    }

    private void ApplyGoal(NutritionGoal? goal, DailySummary? summary)
    {
        GoalCalories = goal?.DailyCalorieTarget ?? summary?.GoalCalories ?? 0;
        ProteinGoalG = goal?.ProteinTargetG ?? 0;
        CarbsGoalG = goal?.CarbTargetG ?? 0;
        FatGoalG = goal?.FatTargetG ?? 0;
    }

    private void ApplyDailyLog(CalAI.Core.DTOs.DailyLogResponse? daily)
    {
        var summary = daily?.DailySummary;

        TodayCalories = summary?.TotalCalories ?? 0;
        ProteinG = summary?.TotalProtein ?? 0;
        CarbsG = summary?.TotalCarbs ?? 0;
        FatG = summary?.TotalFat ?? 0;

        TodayLogs.Clear();

        foreach (var log in daily?.FoodLogs ?? Array.Empty<FoodLog>())
        {
            TodayLogs.Add(new FoodLogItemViewModel(log));
        }

        RebuildMealGroups();
        OnPropertyChanged(nameof(HasLogs));
        OnPropertyChanged(nameof(HasNoLogs));
    }

    private async Task NotifyGoalReachedIfNeededAsync()
    {
        if (notificationService is null
            || SelectedDate != DateOnly.FromDateTime(DateTime.Today)
            || GoalCalories <= 0
            || TodayCalories < GoalCalories
            || hasNotifiedGoalReachedToday)
        {
            return;
        }

        hasNotifiedGoalReachedToday = true;
        try
        {
            await notificationService.NotifyCalorieGoalReachedAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to notify calorie goal reached: {ex}");
        }
    }

    private void RebuildMealGroups()
    {
        MealGroups.Clear();

        foreach (var mealType in Enum.GetValues<MealType>())
        {
            var logs = TodayLogs
                .Where(log => log.MealType == mealType)
                .OrderBy(log => log.LoggedAt)
                .ToArray();

            if (logs.Length == 0)
            {
                continue;
            }

            MealGroups.Add(new MealLogGroupViewModel(mealType.ToString(), logs));
        }
    }

    private void BuildWeekDays(IReadOnlyCollection<DailySummary> summaries)
    {
        var summaryByDate = summaries.ToDictionary(summary => summary.Date);
        var weekStart = GetWeekStart(SelectedDate);
        var today = DateOnly.FromDateTime(DateTime.Today);

        WeekDays.Clear();

        for (var index = 0; index < 7; index++)
        {
            var date = weekStart.AddDays(index);
            summaryByDate.TryGetValue(date, out var summary);

            WeekDays.Add(new DayCalendarItemViewModel(
                date,
                date.ToString("ddd", CultureInfo.InvariantCulture),
                date.Day.ToString(CultureInfo.CurrentCulture),
                summary is null ? CalendarDayStatus.NoData : GetStatus(summary),
                date == SelectedDate,
                date == today));
        }
    }

    private static CalendarDayStatus GetStatus(DailySummary summary)
    {
        if (summary.TotalCalories <= 0 || summary.GoalCalories <= 0)
        {
            return CalendarDayStatus.NoData;
        }

        return summary.TotalCalories <= summary.GoalCalories
            ? CalendarDayStatus.UnderGoal
            : CalendarDayStatus.OverGoal;
    }

    private static DateOnly GetWeekStart(DateOnly date)
    {
        var diff = (int)date.DayOfWeek;
        return date.AddDays(-diff);
    }
}

public sealed partial class FoodLogItemViewModel : ObservableObject
{
    public FoodLogItemViewModel(FoodLog log)
    {
        Id = log.Id;
        MealType = log.MealType;
        FoodName = log.FoodName;
        PortionText = $"{log.PortionGrams:0} g";
        CaloriesText = $"{log.TotalCalories:0} kcal";
        LoggedAt = log.LoggedAt;
    }

    public Guid Id { get; }

    public MealType MealType { get; }

    public string FoodName { get; }

    public string PortionText { get; }

    public string CaloriesText { get; }

    public DateTime LoggedAt { get; }
}

public sealed class MealLogGroupViewModel : ObservableCollection<FoodLogItemViewModel>
{
    public MealLogGroupViewModel(string name, IEnumerable<FoodLogItemViewModel> logs)
        : base(logs)
    {
        Name = name;
    }

    public string Name { get; }
}

public sealed partial class DayCalendarItemViewModel : ObservableObject
{
    public DayCalendarItemViewModel(
        DateOnly date,
        string dayName,
        string dayNumber,
        CalendarDayStatus status,
        bool isSelected,
        bool isToday)
    {
        Date = date;
        DayName = dayName;
        DayNumber = dayNumber;
        Status = status;
        IsSelected = isSelected;
        IsToday = isToday;
    }

    public DateOnly Date { get; }

    public string DayName { get; }

    public string DayNumber { get; }

    public CalendarDayStatus Status { get; }

    public bool IsSelected { get; }

    public bool IsToday { get; }

    public Color DotColor => Status switch
    {
        CalendarDayStatus.UnderGoal => Color.FromArgb("#1F1B28"),
        CalendarDayStatus.OverGoal => Color.FromArgb("#1F1B28"),
        _ => Color.FromArgb("#D9D9E2")
    };

    public Color BackgroundColor => IsSelected
        ? Color.FromArgb("#FFFFFF")
        : Color.FromArgb("#00FFFFFF");

    public Color BorderColor => IsToday && !IsSelected
        ? Color.FromArgb("#D6D6DE")
        : IsSelected
            ? Color.FromArgb("#D6D6DE")
            : Color.FromArgb("#D6D6DE");

    public Color TextColor => IsSelected
        ? Color.FromArgb("#1F1B28")
        : Color.FromArgb("#85858C");

    public Color NumberColor => IsSelected
        ? Color.FromArgb("#1F1B28")
        : IsToday
            ? Color.FromArgb("#1F1B28")
            : Color.FromArgb("#1F1B28");
}

public enum CalendarDayStatus
{
    NoData,
    UnderGoal,
    OverGoal
}
