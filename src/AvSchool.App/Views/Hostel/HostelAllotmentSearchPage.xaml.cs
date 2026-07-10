using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Hostel;

public partial class HostelAllotmentSearchPage : ContentPage
{
    private readonly HostelAllotmentSearchViewModel _viewModel;

    public HostelAllotmentSearchPage(HostelAllotmentSearchViewModel viewModel)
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
