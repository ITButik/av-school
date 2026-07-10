using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Hostel;

public partial class HostelHomePage : ContentPage
{
    private readonly HostelHomeViewModel _viewModel;

    public HostelHomePage(HostelHomeViewModel viewModel)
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
