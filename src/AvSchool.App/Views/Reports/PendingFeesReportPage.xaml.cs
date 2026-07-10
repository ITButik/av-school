using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Reports;

public partial class PendingFeesReportPage : ContentPage
{
    private readonly PendingFeesReportViewModel _viewModel;

    public PendingFeesReportPage(PendingFeesReportViewModel viewModel)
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
