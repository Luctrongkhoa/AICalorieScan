namespace CalAI.Mobile.Views.Controls;

public partial class BottomNavigationBar : ContentView
{
    public static readonly BindableProperty ActiveTabProperty = BindableProperty.Create(
        nameof(ActiveTab),
        typeof(string),
        typeof(BottomNavigationBar),
        string.Empty);

    public BottomNavigationBar()
    {
        InitializeComponent();
    }

    public string ActiveTab
    {
        get => (string)GetValue(ActiveTabProperty);
        set => SetValue(ActiveTabProperty, value);
    }

    private static Task NavigateToAsync(string route)
    {
        var shell = Shell.Current;
        if (shell is null || shell.CurrentState?.Location.OriginalString == route)
        {
            return Task.CompletedTask;
        }

        return shell.GoToAsync(route);
    }

    private async void OnHomeTapped(object sender, TappedEventArgs e) =>
        await NavigateToAsync("//home");

    private async void OnScanButtonClicked(object sender, EventArgs e) =>
        await NavigateToAsync("//scan");

    private async void OnChatTapped(object sender, TappedEventArgs e) =>
        await NavigateToAsync("//chat");

    private async void OnProfileTapped(object sender, TappedEventArgs e) =>
        await NavigateToAsync("//profile");
}
