using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Reports;

public partial class StudentListReportPage : ContentPage
{
    private readonly StudentListReportViewModel _viewModel;

    public StudentListReportPage(StudentListReportViewModel viewModel)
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
