using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Hostel;

public partial class RoomEditPage : ContentPage
{
    private readonly RoomEditViewModel _viewModel;

    public RoomEditPage(RoomEditViewModel viewModel)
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
