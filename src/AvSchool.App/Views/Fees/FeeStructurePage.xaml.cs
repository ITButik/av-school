using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Fees;

public partial class FeeStructurePage : ContentPage
{
    private readonly FeeStructureViewModel _viewModel;

    public FeeStructurePage(FeeStructureViewModel viewModel)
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
