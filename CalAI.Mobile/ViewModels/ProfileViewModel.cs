using System.Collections.ObjectModel;
using System.Globalization;
using CalAI.Core.Models;
using CalAI.Mobile.Models;
using CalAI.Mobile.Services;
using CalAI.Mobile.Views.Auth;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace CalAI.Mobile.ViewModels;

public partial class ProfileViewModel : ObservableObject
{
    private readonly IUserApiService? userApiService;
    private readonly INutritionApiService? nutritionApiService;
    private readonly IFoodApiService? foodApiService;
    private readonly IAuthService? authService;
    private readonly IServiceProvider? serviceProvider;

    public ProfileViewModel()
    {
        BuildEmptyWeek();
    }

    public ProfileViewModel(
        IUserApiService userApiService,
        INutritionApiService nutritionApiService,
        IFoodApiService foodApiService,
        IAuthService authService,
        IServiceProvider serviceProvider)
    {
        this.userApiService = userApiService;
        this.nutritionApiService = nutritionApiService;
        this.foodApiService = foodApiService;
        this.authService = authService;
        this.serviceProvider = serviceProvider;
        BuildEmptyWeek();
    }

    public ObservableCollection<ProfileStatViewModel> Stats { get; } = [];

    public ObservableCollection<WeeklyCalorieBarViewModel> WeeklyBars { get; } = [];

    public IReadOnlyList<ActivityLevelOption> ActivityLevelOptions { get; } =
    [
        new("Sedentary", ActivityLevel.Sedentary),
        new("Lightly Active", ActivityLevel.Light),
        new("Moderately Active", ActivityLevel.Moderate),
        new("Very Active", ActivityLevel.Active)
    ];

    public IReadOnlyList<GoalTypeOption> GoalTypeOptions { get; } =
    [
        new("Lose Weight", GoalType.LoseWeight, "↓"),
        new("Maintain", GoalType.Maintain, "●"),
        new("Gain Muscle", GoalType.GainMuscle, "▲")
    ];

    [ObservableProperty]
    private string name = "CalAI User";

    [ObservableProperty]
    private string email = "Not signed in";

    [ObservableProperty]
    private string initials = "CU";

    [ObservableProperty]
    private float weightKg;

    [ObservableProperty]
    private float heightCm;

    [ObservableProperty]
    private float dailyCalorieTarget;

    [ObservableProperty]
    private ActivityLevelOption? selectedActivityLevel;

    [ObservableProperty]
    private GoalTypeOption? selectedGoalType;

    [ObservableProperty]
    private bool isEditExpanded;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string? statusMessage;

    public string WeightText => WeightKg <= 0 ? "--" : $"{WeightKg:0.#} kg";

    public string HeightText => HeightCm <= 0 ? "--" : $"{HeightCm:0} cm";

    public float Bmi => HeightCm <= 0 ? 0 : WeightKg / MathF.Pow(HeightCm / 100f, 2);

    public string BmiText => Bmi <= 0 ? "--" : Bmi.ToString("0.0", CultureInfo.CurrentCulture);

    public string DailyCalorieTargetText => DailyCalorieTarget <= 0
        ? "--"
        : DailyCalorieTarget.ToString("0", CultureInfo.CurrentCulture);

    public string GoalLabel => SelectedGoalType?.Label ?? "Maintain";

    public string GoalIcon => SelectedGoalType?.Icon ?? "●";

    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);

    partial void OnNameChanged(string value) => Initials = BuildInitials(value);

    partial void OnWeightKgChanged(float value)
    {
        OnPropertyChanged(nameof(WeightText));
        OnPropertyChanged(nameof(Bmi));
        OnPropertyChanged(nameof(BmiText));
        RebuildStats();
    }

    partial void OnHeightCmChanged(float value)
    {
        OnPropertyChanged(nameof(HeightText));
        OnPropertyChanged(nameof(Bmi));
        OnPropertyChanged(nameof(BmiText));
        RebuildStats();
    }

    partial void OnDailyCalorieTargetChanged(float value) =>
        OnPropertyChanged(nameof(DailyCalorieTargetText));

    partial void OnSelectedGoalTypeChanged(GoalTypeOption? value)
    {
        OnPropertyChanged(nameof(GoalLabel));
        OnPropertyChanged(nameof(GoalIcon));
    }

    partial void OnStatusMessageChanged(string? value) =>
        OnPropertyChanged(nameof(HasStatus));

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (userApiService is null)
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
            StatusMessage = null;

            var profileTask = userApiService.GetProfileAsync();
            var goalTask = nutritionApiService?.GetGoalAsync() ?? Task.FromResult<NutritionGoal?>(null);
            var weekStart = GetWeekStart(DateOnly.FromDateTime(DateTime.Today));
            var weeklyTask = foodApiService?.GetWeeklyLogsAsync(weekStart)
                ?? Task.FromResult<IReadOnlyList<DailySummary>?>(Array.Empty<DailySummary>());

            await Task.WhenAll(profileTask, goalTask, weeklyTask);

            ApplyProfile(await profileTask);
            ApplyGoal(await goalTask);
            BuildWeeklyBars(await weeklyTask ?? Array.Empty<DailySummary>());
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ToggleEdit() => IsEditExpanded = !IsEditExpanded;

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (userApiService is null || nutritionApiService is null || SelectedActivityLevel is null || SelectedGoalType is null)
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
            StatusMessage = null;

            var profile = await userApiService.UpdateProfileAsync(new UpdateUserProfileRequest(
                HeightCm,
                WeightKg,
                SelectedActivityLevel.Value,
                SelectedGoalType.Value));

            ApplyProfile(profile);

            var goal = await nutritionApiService.SetGoalAsync();
            ApplyGoal(goal);

            IsEditExpanded = false;
            StatusMessage = "Goals recalculated.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void SignOut()
    {
        authService?.Logout();

        if (serviceProvider is null || Application.Current?.Windows.Count is not > 0)
        {
            StatusMessage = "Signed out.";
            return;
        }

        var signInPage = serviceProvider.GetRequiredService<SignInPage>();
        Application.Current.Windows[0].Page = new NavigationPage(signInPage)
        {
            BarBackgroundColor = Color.FromArgb("#F2F2F7"),
            BarTextColor = Colors.White
        };
    }

    private void ApplyProfile(UserProfileResponse? profile)
    {
        if (profile is null)
        {
            RebuildStats();
            return;
        }

        Name = profile.Name;
        Email = profile.Email;
        WeightKg = profile.WeightKg;
        HeightCm = profile.HeightCm;
        SelectedActivityLevel = ActivityLevelOptions.FirstOrDefault(option => option.Value == profile.ActivityLevel)
            ?? ActivityLevelOptions[0];
        SelectedGoalType = GoalTypeOptions.FirstOrDefault(option => option.Value == profile.GoalType)
            ?? GoalTypeOptions[1];

        RebuildStats();
    }

    private void ApplyGoal(NutritionGoal? goal)
    {
        DailyCalorieTarget = goal?.DailyCalorieTarget ?? 0;

        foreach (var bar in WeeklyBars)
        {
            bar.GoalCalories = DailyCalorieTarget;
        }
    }

    private void RebuildStats()
    {
        Stats.Clear();
        Stats.Add(new ProfileStatViewModel("Current Weight", WeightText));
        Stats.Add(new ProfileStatViewModel("Height", HeightText));
        Stats.Add(new ProfileStatViewModel("BMI", BmiText));
    }

    private void BuildEmptyWeek() => BuildWeeklyBars(Array.Empty<DailySummary>());

    private void BuildWeeklyBars(IReadOnlyCollection<DailySummary> summaries)
    {
        var byDate = summaries.ToDictionary(summary => summary.Date);
        var weekStart = GetWeekStart(DateOnly.FromDateTime(DateTime.Today));

        WeeklyBars.Clear();

        for (var index = 0; index < 7; index++)
        {
            var date = weekStart.AddDays(index);
            byDate.TryGetValue(date, out var summary);

            WeeklyBars.Add(new WeeklyCalorieBarViewModel(
                date.ToString("ddd", CultureInfo.CurrentCulture),
                summary?.TotalCalories ?? 0,
                summary?.GoalCalories > 0 ? summary.GoalCalories : DailyCalorieTarget));
        }
    }

    private static DateOnly GetWeekStart(DateOnly date)
    {
        var diff = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        return date.AddDays(-diff);
    }

    private static string BuildInitials(string value)
    {
        var parts = value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Take(2)
            .Select(part => char.ToUpperInvariant(part[0]))
            .ToArray();

        return parts.Length == 0 ? "CU" : new string(parts);
    }
}

public sealed record ActivityLevelOption(string Label, ActivityLevel Value)
{
    public override string ToString() => Label;
}

public sealed record GoalTypeOption(string Label, GoalType Value, string Icon)
{
    public override string ToString() => Label;
}

public sealed partial class ProfileStatViewModel(string label, string value) : ObservableObject
{
    public string Label { get; } = label;

    public string Value { get; } = value;
}

public sealed partial class WeeklyCalorieBarViewModel(string dayLabel, float calories, float goalCalories) : ObservableObject
{
    public string DayLabel { get; } = dayLabel;

    [ObservableProperty]
    private float calories = calories;

    [ObservableProperty]
    private float goalCalories = goalCalories;
}
