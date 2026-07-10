using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Students;

public partial class StudentListPage : ContentPage
{
    private readonly StudentListViewModel _viewModel;

    public StudentListPage(StudentListViewModel viewModel)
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
