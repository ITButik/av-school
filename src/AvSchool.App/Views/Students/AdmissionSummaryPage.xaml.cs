using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Students;

public partial class AdmissionSummaryPage : ContentPage
{
    private readonly AdmissionSummaryViewModel _viewModel;

    public AdmissionSummaryPage(AdmissionSummaryViewModel viewModel)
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
