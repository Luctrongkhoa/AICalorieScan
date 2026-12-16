using CalAI.Mobile.ViewModels.Auth;

namespace CalAI.Mobile.Views.Auth;

public partial class SignUpPage : ContentPage
{
    public SignUpPage(SignUpViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
