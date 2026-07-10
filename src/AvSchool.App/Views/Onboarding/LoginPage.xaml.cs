using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Onboarding;

public partial class LoginPage : ContentPage
{
    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
