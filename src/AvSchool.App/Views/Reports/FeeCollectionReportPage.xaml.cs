using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Reports;

public partial class FeeCollectionReportPage : ContentPage
{
    private readonly FeeCollectionReportViewModel _viewModel;

    public FeeCollectionReportPage(FeeCollectionReportViewModel viewModel)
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
