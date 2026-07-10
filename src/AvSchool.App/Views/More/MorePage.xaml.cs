using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.More;

public partial class MorePage : ContentPage
{
    public MorePage(MoreViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
