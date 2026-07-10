using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Fees;

public partial class FeeCollectionPage : ContentPage
{
    private readonly FeeCollectionViewModel _viewModel;

    public FeeCollectionPage(FeeCollectionViewModel viewModel)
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
