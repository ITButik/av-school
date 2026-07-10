using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Hostel;

public partial class HostelAllotmentPage : ContentPage
{
    private readonly HostelAllotmentViewModel _viewModel;

    public HostelAllotmentPage(HostelAllotmentViewModel viewModel)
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
