using CalAI.Mobile.ViewModels.Auth;

namespace CalAI.Mobile.Views.Auth;

public partial class SignInPage : ContentPage
{
    public SignInPage(SignInViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
