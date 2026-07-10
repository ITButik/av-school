using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Fees;

public partial class FeeCategoryRatesPage : ContentPage
{
    private readonly FeeCategoryRatesViewModel _viewModel;

    public FeeCategoryRatesPage(FeeCategoryRatesViewModel viewModel)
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
