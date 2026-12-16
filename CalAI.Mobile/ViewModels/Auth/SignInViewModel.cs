using System.Text.RegularExpressions;
using CalAI.Core.DTOs;
using CalAI.Mobile.Services;
using CalAI.Mobile.Views.Auth;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace CalAI.Mobile.ViewModels.Auth;

public partial class SignInViewModel(IAuthApiService authApiService, IServiceProvider serviceProvider) : ObservableObject
{
    private static readonly Regex EmailRegex = new("^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$", RegexOptions.Compiled);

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

    public bool IsPasswordHidden => !IsPasswordVisible;

    public string PasswordToggleIcon => IsPasswordVisible ? "🙈" : "👁";

    [RelayCommand]
    private async Task SignInAsync()
    {
        if (IsLoading)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(Email) || !EmailRegex.IsMatch(Email.Trim()))
        {
            await ShowAlertAsync("Email không hợp lệ");
            return;
        }

        if (string.IsNullOrWhiteSpace(Password))
        {
            await ShowAlertAsync("Vui lòng nhập mật khẩu");
            return;
        }

        try
        {
            IsLoading = true;
            await authApiService.LoginAsync(new LoginRequest(Email.Trim(), Password));
            await NavigateAfterAuthAsync();
        }
        catch
        {
            await ShowAlertAsync("Email hoặc mật khẩu không đúng");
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
    private async Task NavigateToSignUpAsync()
    {
        await GetNavigationPage().PushAsync(serviceProvider.GetRequiredService<SignUpPage>());
    }

    [RelayCommand]
    private async Task ForgotPasswordAsync()
    {
        await GetNavigationPage().PushAsync(serviceProvider.GetRequiredService<ForgotPasswordPage>());
    }

    private async Task NavigateAfterAuthAsync()
    {
        var shell = serviceProvider.GetRequiredService<AppShell>();
        Application.Current!.Windows[0].Page = shell;
        await shell.GoToAsync("//home");
    }

    private static INavigation GetNavigationPage() =>
        Application.Current!.Windows[0].Page!.Navigation;

    private static Task ShowAlertAsync(string message) =>
        Application.Current!.Windows[0].Page!.DisplayAlert("CalAI", message, "OK");
}
