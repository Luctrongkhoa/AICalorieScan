using CalAI.Mobile.ViewModels;

namespace CalAI.Mobile.Views.Onboarding;

public partial class OnboardingPage : ContentPage
{
    private OnboardingViewModel? viewModel;

    public OnboardingPage()
        : this(new OnboardingViewModel())
    {
    }

    public OnboardingPage(OnboardingViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnBindingContextChanged()
    {
        if (viewModel is not null)
        {
            viewModel.Completed -= OnCompleted;
        }

        base.OnBindingContextChanged();

        viewModel = BindingContext as OnboardingViewModel;

        if (viewModel is not null)
        {
            viewModel.Completed += OnCompleted;
        }
    }

    private async void OnCompleted(object? sender, EventArgs e)
    {
        if (Navigation.ModalStack.Count > 0)
        {
            await Navigation.PopModalAsync();
        }
    }
}
