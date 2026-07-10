using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Hostel;

public partial class RoomListPage : ContentPage
{
    private readonly RoomListViewModel _viewModel;

    public RoomListPage(RoomListViewModel viewModel)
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
