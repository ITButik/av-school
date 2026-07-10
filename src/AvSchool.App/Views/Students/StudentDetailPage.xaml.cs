using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Students;

public partial class StudentDetailPage : ContentPage
{
    private readonly StudentDetailViewModel _viewModel;

    public StudentDetailPage(StudentDetailViewModel viewModel)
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
