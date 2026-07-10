using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Fees;

public partial class FeeCollectionSearchPage : ContentPage
{
    private readonly FeeCollectionSearchViewModel _viewModel;

    public FeeCollectionSearchPage(FeeCollectionSearchViewModel viewModel)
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
