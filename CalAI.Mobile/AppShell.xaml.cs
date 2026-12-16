namespace CalAI.Mobile;

public partial class AppShell : Shell
{
    private static bool routesRegistered;

    public AppShell()
    {
        InitializeComponent();
        RegisterRoutes();
    }

    private static void RegisterRoutes()
    {
        if (routesRegistered)
        {
            return;
        }

        Routing.RegisterRoute("signin", typeof(Views.Auth.SignInPage));
        Routing.RegisterRoute("signup", typeof(Views.Auth.SignUpPage));
        Routing.RegisterRoute("forgotpassword", typeof(Views.Auth.ForgotPasswordPage));
        Routing.RegisterRoute("onboarding", typeof(Views.Onboarding.OnboardingPage));
        routesRegistered = true;
    }
}
