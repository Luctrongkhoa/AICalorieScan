using System.Text.RegularExpressions;
using CalAI.Core.DTOs;
using CalAI.Core.Models;
using CalAI.Mobile.Services;
using CalAI.Mobile.Views.Auth;
using CalAI.Mobile.Views.Onboarding;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace CalAI.Mobile.ViewModels.Auth;

public partial class SignUpViewModel(IAuthApiService authApiService, IServiceProvider serviceProvider) : ObservableObject
{
    private static readonly Regex EmailRegex = new("^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$", RegexOptions.Compiled);

    [ObservableProperty]
    private string firstName = string.Empty;

    [ObservableProperty]
    private string lastName = string.Empty;

    [ObservableProperty]
    private string email = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPasswordHidden))]
    [NotifyPropertyChangedFor(nameof(PasswordToggleIcon))]
    private bool isPasswordVisible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PasswordStrengthText))]
    [NotifyPropertyChangedFor(nameof(PasswordStrengthColor))]
    [NotifyPropertyChangedFor(nameof(StrengthBar1Color))]
    [NotifyPropertyChangedFor(nameof(StrengthBar2Color))]
    [NotifyPropertyChangedFor(nameof(StrengthBar3Color))]
    [NotifyPropertyChangedFor(nameof(StrengthBar4Color))]
    private int passwordStrength;

    public bool IsPasswordHidden => !IsPasswordVisible;

    public string PasswordToggleIcon => IsPasswordVisible ? "🙈" : "👁";

    public string PasswordStrengthText => PasswordStrength switch
    {
        1 => "Yếu",
        2 => "Trung bình",
        3 => "Mạnh",
        4 => "Rất mạnh",
        _ => string.Empty
    };

    public Color PasswordStrengthColor => PasswordStrength switch
    {
        1 => Color.FromArgb("#FF5252"),
        2 or 3 => Color.FromArgb("#FFD740"),
        4 => Color.FromArgb("#00C853"),
        _ => Color.FromArgb("#2a2a2a")
    };

    public Color StrengthBar1Color => GetBarColor(1);
    public Color StrengthBar2Color => GetBarColor(2);
    public Color StrengthBar3Color => GetBarColor(3);
    public Color StrengthBar4Color => GetBarColor(4);

    partial void OnPasswordChanged(string value)
    {
        PasswordStrength = CalculatePasswordStrength(value);
    }

    [RelayCommand]
    private async Task SignUpAsync()
    {
        if (IsLoading)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(FirstName)
            || string.IsNullOrWhiteSpace(LastName)
            || string.IsNullOrWhiteSpace(Email)
            || string.IsNullOrWhiteSpace(Password))
        {
            await ShowAlertAsync("Vui lòng nhập đầy đủ thông tin");
            return;
        }

        if (!EmailRegex.IsMatch(Email.Trim()))
        {
            await ShowAlertAsync("Email không hợp lệ");
            return;
        }

        if (PasswordStrength < 2)
        {
            await ShowAlertAsync("Mật khẩu cần ít nhất 8 ký tự");
            return;
        }

        try
        {
            IsLoading = true;
            var name = $"{FirstName.Trim()} {LastName.Trim()}".Trim();

            await authApiService.RegisterAsync(new RegisterRequest(
                Email.Trim(),
                Password,
                name,
                DateOnly.FromDateTime(DateTime.Today.AddYears(-25)),
                Gender.Other,
                170,
                70,
                ActivityLevel.Moderate,
                GoalType.Maintain));

            var shell = serviceProvider.GetRequiredService<AppShell>();
            Application.Current!.Windows[0].Page = shell;

            await shell.Navigation.PushModalAsync(new NavigationPage(serviceProvider.GetRequiredService<OnboardingPage>())
            {
                BarBackgroundColor = Color.FromArgb("#0A0A0A"),
                BarTextColor = Colors.White
            });
        }
        catch (Exception ex)
        {
            await ShowAlertAsync(ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void TogglePassword()
    {
        IsPasswordVisible = !IsPasswordVisible;
    }

    [RelayCommand]
    private async Task NavigateToSignInAsync()
    {
        await Application.Current!.Windows[0].Page!.Navigation.PopAsync();
    }

    private static int CalculatePasswordStrength(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return 0;
        }

        if (value.Length < 8)
        {
            return 1;
        }

        var strength = 2;
        if (value.Any(char.IsUpper))
        {
            strength = 3;
        }

        if (strength == 3 && value.Any(char.IsDigit) && value.Any(ch => !char.IsLetterOrDigit(ch)))
        {
            strength = 4;
        }

        return strength;
    }

    private Color GetBarColor(int index) =>
        PasswordStrength >= index ? PasswordStrengthColor : Color.FromArgb("#2a2a2a");

    private static Task ShowAlertAsync(string message) =>
        Application.Current!.Windows[0].Page!.DisplayAlert("CalAI", message, "OK");
}
