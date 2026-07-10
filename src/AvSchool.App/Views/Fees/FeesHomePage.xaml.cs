using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Fees;

public partial class FeesHomePage : ContentPage
{
    private readonly FeesHomeViewModel _viewModel;

    public FeesHomePage(FeesHomeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.InitializeCommand.Execute(null);
    }
}
