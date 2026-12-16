using System.Reflection;
using CalAI.Mobile.Services;
using CalAI.Mobile.ViewModels;
using CalAI.Mobile.ViewModels.Auth;
using CalAI.Mobile.Views;
using CalAI.Mobile.Views.Auth;
using CalAI.Mobile.Views.Onboarding;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Configuration;
using Microsoft.Maui.Handlers;
using Plugin.LocalNotification;
#if ANDROID
using AndroidX.AppCompat.Widget;
#endif

namespace CalAI.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseLocalNotification();

#if ANDROID
        EntryHandler.Mapper.AppendToMapping("DisableEmojiCompat", (handler, view) =>
        {
            if (handler.PlatformView is IEmojiCompatConfigurationView emojiView)
            {
                emojiView.EmojiCompatEnabled = false;
            }
        });
#endif

        using var appSettingsStream = Assembly
            .GetExecutingAssembly()
            .GetManifestResourceStream("CalAI.Mobile.appsettings.json");

        if (appSettingsStream is not null)
        {
            builder.Configuration.AddJsonStream(appSettingsStream);
        }

        builder.Services.AddTransient<AppShell>();

        builder.Services.AddTransient<HomePage>();
        builder.Services.AddTransient<ScanPage>();
        builder.Services.AddTransient<ChatPage>();
        builder.Services.AddTransient<ProfilePage>();
        builder.Services.AddTransient<OnboardingPage>();
        builder.Services.AddTransient<SignInPage>();
        builder.Services.AddTransient<SignUpPage>();
        builder.Services.AddTransient<ForgotPasswordPage>();

        builder.Services.AddTransient<HomeViewModel>();
        builder.Services.AddTransient<ScanViewModel>();
        builder.Services.AddTransient<ChatViewModel>();
        builder.Services.AddTransient<ProfileViewModel>();
        builder.Services.AddTransient<OnboardingViewModel>();
        builder.Services.AddTransient<SignInViewModel>();
        builder.Services.AddTransient<SignUpViewModel>();

        builder.Services.AddSingleton<IAccessTokenStore, AccessTokenStore>();
        builder.Services.AddTransient<AuthHeaderHandler>();

        builder.Services.AddHttpClient<ICalAiApiClient, CalAiApiClient>((serviceProvider, client) =>
            {
                var configuration = serviceProvider.GetRequiredService<IConfiguration>();
                var baseAddress = configuration["ApiSettings:BaseAddress"];
                client.BaseAddress = new Uri(ResolveApiBaseAddress(baseAddress), UriKind.Absolute);
            })
            .AddHttpMessageHandler<AuthHeaderHandler>();

        builder.Services.AddHttpClient<IApiService, ApiService>((serviceProvider, client) =>
            {
                var configuration = serviceProvider.GetRequiredService<IConfiguration>();
                var baseAddress = configuration["ApiSettings:BaseAddress"];
                client.BaseAddress = new Uri(ResolveApiBaseAddress(baseAddress), UriKind.Absolute);
            });

        builder.Services.AddTransient<IAuthApiService, AuthApiService>();
        builder.Services.AddTransient<IAuthService, AuthService>();
        builder.Services.AddTransient<IFoodApiService, FoodApiService>();
        builder.Services.AddTransient<IChatApiService, ChatApiService>();
        builder.Services.AddTransient<INutritionApiService, NutritionApiService>();
        builder.Services.AddTransient<IUserApiService, UserApiService>();
        builder.Services.AddSingleton<CalAI.Mobile.Services.INotificationService, NotificationService>();

        return builder.Build();
    }

    private static string ResolveApiBaseAddress(string? configuredBaseAddress)
    {
        if (string.IsNullOrWhiteSpace(configuredBaseAddress))
        {
            throw new InvalidOperationException("ApiSettings:BaseAddress is not configured.");
        }

        if (configuredBaseAddress.Contains("10.0.2.2", StringComparison.Ordinal)
            && (DeviceInfo.Current.Platform == DevicePlatform.iOS
                || DeviceInfo.Current.Platform == DevicePlatform.MacCatalyst)
            && DeviceInfo.Current.DeviceType == DeviceType.Virtual)
        {
            return configuredBaseAddress.Replace("10.0.2.2", "localhost", StringComparison.Ordinal);
        }

        return configuredBaseAddress;
    }
}
