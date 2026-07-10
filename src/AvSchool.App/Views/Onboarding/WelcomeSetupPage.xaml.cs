using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Onboarding;

public partial class WelcomeSetupPage : ContentPage
{
    public WelcomeSetupPage(SetupViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
