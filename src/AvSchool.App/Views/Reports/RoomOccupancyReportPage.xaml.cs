using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Reports;

public partial class RoomOccupancyReportPage : ContentPage
{
    private readonly RoomOccupancyReportViewModel _viewModel;

    public RoomOccupancyReportPage(RoomOccupancyReportViewModel viewModel)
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
