using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Reports;

public partial class HostelAllotmentsReportPage : ContentPage
{
    private readonly HostelAllotmentsReportViewModel _viewModel;

    public HostelAllotmentsReportPage(HostelAllotmentsReportViewModel viewModel)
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
