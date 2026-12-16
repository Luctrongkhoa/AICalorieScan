using CalAI.Core.DTOs;
using CalAI.Mobile.Models;
using CalAI.Core.Models;
using CalAI.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Globalization;

namespace CalAI.Mobile.ViewModels;

public partial class OnboardingViewModel : ObservableObject
{
    public const string OnboardingCompleteKey = "IsOnboardingComplete";

    private readonly IUserApiService? userApiService;
    private readonly INutritionApiService? nutritionApiService;

    public OnboardingViewModel()
    {
    }

    public OnboardingViewModel(IUserApiService userApiService, INutritionApiService nutritionApiService)
    {
        this.userApiService = userApiService;
        this.nutritionApiService = nutritionApiService;
    }

    public event EventHandler? Completed;

    public IReadOnlyList<OnboardingStepViewModel> Steps { get; } =
    [
        new(0, "🧬", "About You", "Age and gender help estimate your baseline energy needs."),
        new(1, "📏", "Body Metrics", "Height and weight are used to calculate calorie targets."),
        new(2, "🎯", "Your Plan", "Pick your activity level and goal to generate your first targets.")
    ];

    public IReadOnlyList<GenderOption> GenderOptions { get; } =
    [
        new("Male", Gender.Male),
        new("Female", Gender.Female),
        new("Other", Gender.Other)
    ];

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
    [NotifyPropertyChangedFor(nameof(IsFirstStep))]
    [NotifyPropertyChangedFor(nameof(IsFinalStep))]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    private int currentStep;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string email = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private DateTime birthDate = DateTime.Today.AddYears(-25);

    [ObservableProperty]
    private GenderOption? selectedGender;

    [ObservableProperty]
    private float heightCm = 170;

    [ObservableProperty]
    private string heightCmText = "170";

    [ObservableProperty]
    private float weightKg = 70;

    [ObservableProperty]
    private string weightKgText = "70";

    [ObservableProperty]
    private ActivityLevelOption? selectedActivityLevel;

    [ObservableProperty]
    private GoalTypeOption? selectedGoalType;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? accountErrorMessage;

    public bool IsFirstStep => CurrentStep == 0;

    public bool IsFinalStep => CurrentStep == Steps.Count - 1;

    public string ProgressText => $"{CurrentStep + 1}/{Steps.Count}";

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasAccountError => !string.IsNullOrWhiteSpace(AccountErrorMessage);

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));

    partial void OnAccountErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasAccountError));

    partial void OnEmailChanged(string value)
    {
        AccountErrorMessage = null;
    }

    partial void OnCurrentStepChanged(int value)
    {
        OnPropertyChanged(nameof(IsFirstStep));
        OnPropertyChanged(nameof(IsFinalStep));
        OnPropertyChanged(nameof(ProgressText));
    }

    partial void OnHeightCmChanged(float value)
    {
        var text = value.ToString("0.#", CultureInfo.CurrentCulture);
        if (HeightCmText != text)
        {
            HeightCmText = text;
        }
    }

    partial void OnHeightCmTextChanged(string value)
    {
        if (float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out var parsed)
            && parsed > 0
            && Math.Abs(HeightCm - parsed) > 0.01f)
        {
            HeightCm = parsed;
        }
    }

    partial void OnWeightKgChanged(float value)
    {
        var text = value.ToString("0.#", CultureInfo.CurrentCulture);
        if (WeightKgText != text)
        {
            WeightKgText = text;
        }
    }

    partial void OnWeightKgTextChanged(string value)
    {
        if (float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out var parsed)
            && parsed > 0
            && Math.Abs(WeightKg - parsed) > 0.01f)
        {
            WeightKg = parsed;
        }
    }

    [RelayCommand]
    private async Task NextAsync()
    {
        if (IsBusy)
        {
            return;
        }

        if (CurrentStep < Steps.Count - 1)
        {
            ErrorMessage = null;
            CurrentStep++;
        }
    }

    [RelayCommand]
    private void Back()
    {
        if (CurrentStep > 0)
        {
            CurrentStep--;
        }
    }

    [RelayCommand]
    private async Task CompleteAsync()
    {
        if (userApiService is null || nutritionApiService is null)
        {
            return;
        }

        if (IsBusy)
        {
            return;
        }

        if (!Validate())
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = null;

            await userApiService.UpdateProfileAsync(new UpdateUserProfileRequest(
                HeightCm,
                WeightKg,
                SelectedActivityLevel!.Value,
                SelectedGoalType!.Value));
            await nutritionApiService.SetGoalAsync();
            await SecureStorage.Default.SetAsync(OnboardingCompleteKey, bool.TrueString);

            Completed?.Invoke(this, EventArgs.Empty);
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

    private bool Validate()
    {
        if (SelectedGender is null
            || SelectedActivityLevel is null
            || SelectedGoalType is null
            || HeightCm <= 0
            || WeightKg <= 0)
        {
            ErrorMessage = "Complete all fields to continue.";
            return false;
        }
        return true;
    }
}

public sealed record GenderOption(string Label, Gender Value)
{
    public override string ToString() => Label;
}

public sealed class OnboardingStepViewModel(int index, string emoji, string title, string subtitle)
{
    public int Index { get; } = index;

    public string Emoji { get; } = emoji;

    public string Title { get; } = title;

    public string Subtitle { get; } = subtitle;

    public bool IsStep1 => Index == 0;

    public bool IsStep2 => Index == 1;

    public bool IsStep3 => Index == 2;

    public bool IsStep4 => Index == 3;
}
