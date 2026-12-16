using CalAI.Mobile.ViewModels;
using CalAI.Mobile.Services;
using CalAI.Mobile.Views.Auth;
using CalAI.Mobile.Views.Onboarding;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;

namespace CalAI.Mobile;

public partial class App : Application
{
    private readonly IServiceProvider serviceProvider;

    public static IServiceProvider? Services { get; private set; }

    public App(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        this.serviceProvider = serviceProvider;
        Services = serviceProvider;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(CreateAuthRootPage());
        window.Created += async (_, _) => await InitializeStartupFlowAsync(window);
        return window;
    }

    private NavigationPage CreateAuthRootPage() =>
        new(serviceProvider.GetRequiredService<SignInPage>())
        {
            BarBackgroundColor = Color.FromArgb("#F2F2F7"),
            BarTextColor = Colors.White
        };

    private async Task InitializeStartupFlowAsync(Window window)
    {
        var tokenStore = serviceProvider.GetRequiredService<IAccessTokenStore>();
        var token = await tokenStore.GetTokenAsync();

        if (string.IsNullOrWhiteSpace(token))
        {
            return;
        }

        window.Page = serviceProvider.GetRequiredService<AppShell>();
        await ScheduleMealRemindersAsync();
    }

    private async Task ScheduleMealRemindersAsync()
    {
        var notificationService = serviceProvider.GetService<INotificationService>();
        if (notificationService is not null)
        {
            try
            {
                await notificationService.ScheduleDailyMealRemindersAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to schedule meal reminders: {ex}");
            }
        }
    }
}
