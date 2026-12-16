using CalAI.Core.DTOs;
using CalAI.Core.Models;
using CalAI.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Diagnostics;

namespace CalAI.Mobile.ViewModels;

public partial class ScanViewModel : ObservableObject
{
    private readonly IFoodApiService? foodApiService;
    private readonly IApiService? apiService;
    private readonly INotificationService? notificationService;
    private readonly INutritionApiService? nutritionApiService;
    private byte[]? capturedImageBytes;

    public ScanViewModel()
        : this(null, null, null, null)
    {
    }

    public ScanViewModel(
        IFoodApiService? foodApiService,
        IApiService? apiService,
        INotificationService? notificationService,
        INutritionApiService? nutritionApiService)
    {
        this.foodApiService = foodApiService;
        this.apiService = apiService;
        this.notificationService = notificationService;
        this.nutritionApiService = nutritionApiService;
    }

    [ObservableProperty]
    private ImageSource? capturedImage;

    [ObservableProperty]
    private bool isAnalyzing;

    [ObservableProperty]
    private FoodScanResponse? scanResult;

    [ObservableProperty]
    private MealType selectedMealType = MealType.Lunch;

    [ObservableProperty]
    private float portionGrams;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private DateTime? capturedAt;

    public float AdjustedCalories => ScanResult is null
        ? 0
        : ScanResult.CaloriesPer100g * Math.Max(PortionGrams, 0) / 100f;

    public bool HasCapturedImage => CapturedImage is not null;

    public bool HasNoCapturedImage => !HasCapturedImage;

    public bool HasScanResult => ScanResult is not null;

    public bool HasNoScanResult => !HasScanResult;

    public bool HasCapturedImageWithoutScanResult => HasCapturedImage && HasNoScanResult;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);

    public string FoodNameText => ScanResult?.FoodName ?? string.Empty;

    public string NutritionSourceText => ScanResult is null ? string.Empty : "AI nutrition estimate";

    public string CapturedAtText => CapturedAt is null ? string.Empty : CapturedAt.Value.ToString("h:mm tt");

    public string AdjustedCaloriesText => $"{AdjustedCalories:0}";

    public string ProteinText => $"{AdjustedMacro(ScanResult?.Protein ?? 0):0}g";

    public string CarbsText => $"{AdjustedMacro(ScanResult?.Carbs ?? 0):0}g";

    public string FatText => $"{AdjustedMacro(ScanResult?.Fat ?? 0):0}g";

    public bool IsBreakfastSelected => SelectedMealType == MealType.Breakfast;

    public bool IsLunchSelected => SelectedMealType == MealType.Lunch;

    public bool IsDinnerSelected => SelectedMealType == MealType.Dinner;

    public bool IsSnackSelected => SelectedMealType == MealType.Snack;

    partial void OnCapturedImageChanged(ImageSource? value)
    {
        OnPropertyChanged(nameof(HasCapturedImage));
        OnPropertyChanged(nameof(HasNoCapturedImage));
        OnPropertyChanged(nameof(HasCapturedImageWithoutScanResult));
    }

    partial void OnScanResultChanged(FoodScanResponse? value)
    {
        if (value is not null)
        {
            PortionGrams = value.PortionGrams;
        }

        OnPropertyChanged(nameof(HasScanResult));
        OnPropertyChanged(nameof(HasNoScanResult));
        OnPropertyChanged(nameof(HasCapturedImageWithoutScanResult));
        OnPropertyChanged(nameof(FoodNameText));
        OnPropertyChanged(nameof(NutritionSourceText));
        NotifyNutritionChanged();
    }

    partial void OnPortionGramsChanged(float value) => NotifyNutritionChanged();

    partial void OnSelectedMealTypeChanged(MealType value)
    {
        OnPropertyChanged(nameof(IsBreakfastSelected));
        OnPropertyChanged(nameof(IsLunchSelected));
        OnPropertyChanged(nameof(IsDinnerSelected));
        OnPropertyChanged(nameof(IsSnackSelected));
    }

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));

    partial void OnStatusMessageChanged(string? value) => OnPropertyChanged(nameof(HasStatus));

    partial void OnCapturedAtChanged(DateTime? value) => OnPropertyChanged(nameof(CapturedAtText));

    [RelayCommand]
    private async Task TakePhotoAsync()
    {
        try
        {
            ErrorMessage = null;
            StatusMessage = null;
            TryPerformHapticClick();

            if (!MediaPicker.Default.IsCaptureSupported)
            {
                ErrorMessage = "Camera is not available on this device.";
                return;
            }

            var photo = await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions
            {
                Title = "Scan meal"
            });

            await LoadImageAsync(photo);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    public async Task PickFromGalleryAsync()
    {
        try
        {
            ErrorMessage = null;
            StatusMessage = null;
            TryPerformHapticClick();

            var permissionStatus = await EnsureGalleryPermissionAsync();
            if (permissionStatus != PermissionStatus.Granted)
            {
                ErrorMessage = "Please allow photo access to choose an image from Gallery.";
                return;
            }

            var photo = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
            {
                Title = "Choose meal photo"
            });

            await LoadImageAsync(photo);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task AnalyzeAsync()
    {
        if (capturedImageBytes is null || capturedImageBytes.Length == 0 || IsAnalyzing)
        {
            return;
        }

        if (foodApiService is null)
        {
            ErrorMessage = "Food scanning service is not available.";
            return;
        }

        try
        {
            IsAnalyzing = true;
            ErrorMessage = null;
            StatusMessage = null;
            ScanResult = null;

            var request = new FoodScanRequest(Convert.ToBase64String(capturedImageBytes), SelectedMealType);
            ScanResult = await foodApiService.ScanAsync(request);
            if (ScanResult is null)
            {
                ErrorMessage = "Không nhận được kết quả dinh dưỡng từ AI. Vui lòng thử lại.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsAnalyzing = false;
        }
    }

    [RelayCommand]
    private async Task SaveLogAsync()
    {
        if (ScanResult is null)
        {
            await AnalyzeAsync();
        }

        if (ScanResult is null)
        {
            return;
        }

        if (apiService is null)
        {
            ErrorMessage = "Food logging service is not available.";
            return;
        }

        try
        {
            ErrorMessage = null;
            StatusMessage = null;

            var request = new CreateFoodLogRequest(
                SelectedMealType,
                ScanResult.FoodName,
                ScanResult.CaloriesPer100g,
                Math.Max(PortionGrams, 0),
                AdjustedMacro(ScanResult.Protein),
                AdjustedMacro(ScanResult.Carbs),
                AdjustedMacro(ScanResult.Fat),
                null);

            await apiService.PostAsync<CreateFoodLogRequest, object>("api/food/log", request);
            HapticFeedback.Default.Perform(HapticFeedbackType.Click);

            await NotifyRemainingCaloriesAfterSaveAsync();
            Retry();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void Done()
    {
        Retry();
    }

    [RelayCommand]
    private void Retry()
    {
        capturedImageBytes = null;
        CapturedImage = null;
        ScanResult = null;
        PortionGrams = 0;
        CapturedAt = null;
        ErrorMessage = null;
        StatusMessage = null;
    }

    [RelayCommand]
    private void SelectMealType(string? mealType)
    {
        if (Enum.TryParse<MealType>(mealType, out var parsed))
        {
            SelectedMealType = parsed;
        }
    }

    private async Task LoadImageAsync(FileResult? photo)
    {
        if (photo is null)
        {
            return;
        }

        await using var stream = await photo.OpenReadAsync();
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream);

        capturedImageBytes = memoryStream.ToArray();
        CapturedImage = ImageSource.FromStream(() => new MemoryStream(capturedImageBytes));
        CapturedAt = DateTime.Now;
        ScanResult = null;
        PortionGrams = 0;
    }

    private static async Task<PermissionStatus> EnsureGalleryPermissionAsync()
    {
#if ANDROID
        var status = await Permissions.CheckStatusAsync<AndroidGalleryPermission>();
        return status == PermissionStatus.Granted
            ? status
            : await Permissions.RequestAsync<AndroidGalleryPermission>();
#else
        return PermissionStatus.Granted;
#endif
    }

    private static void TryPerformHapticClick()
    {
        try
        {
            HapticFeedback.Default.Perform(HapticFeedbackType.Click);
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

    private float AdjustedMacro(float value)
    {
        if (ScanResult is null || ScanResult.PortionGrams <= 0)
        {
            return 0;
        }

        return value * Math.Max(PortionGrams, 0) / ScanResult.PortionGrams;
    }

    private async Task NotifyRemainingCaloriesAfterSaveAsync()
    {
        if (notificationService is null)
        {
            return;
        }

        try
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var dailyLog = foodApiService is null
                ? null
                : await foodApiService.GetDailyLogsAsync(today);
            var consumedCalories = dailyLog?.DailySummary.TotalCalories ?? AdjustedCalories;
            var goalCalories = dailyLog?.DailySummary.GoalCalories ?? 0;

            if (goalCalories <= 0 && nutritionApiService is not null)
            {
                var goal = await nutritionApiService.GetGoalAsync();
                goalCalories = goal?.DailyCalorieTarget ?? 0;
            }

            await notificationService.NotifyRemainingCaloriesAsync(
                goalCalories - consumedCalories,
                consumedCalories,
                goalCalories);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to notify remaining calories: {ex}");
        }
    }

    private void NotifyNutritionChanged()
    {
        OnPropertyChanged(nameof(AdjustedCalories));
        OnPropertyChanged(nameof(AdjustedCaloriesText));
        OnPropertyChanged(nameof(ProteinText));
        OnPropertyChanged(nameof(CarbsText));
        OnPropertyChanged(nameof(FatText));
    }

    private sealed record CreateFoodLogRequest(
        MealType MealType,
        string FoodName,
        float CaloriesPer100g,
        float PortionGrams,
        float ProteinG,
        float CarbsG,
        float FatG,
        string? ImageUrl);

#if ANDROID
    private sealed class AndroidGalleryPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            OperatingSystem.IsAndroidVersionAtLeast(33)
                ? [(Android.Manifest.Permission.ReadMediaImages, true)]
                : [(Android.Manifest.Permission.ReadExternalStorage, true)];
    }
#endif
}
