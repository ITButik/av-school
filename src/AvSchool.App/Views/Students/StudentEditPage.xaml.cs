using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Students;

public partial class StudentEditPage : ContentPage
{
    private readonly StudentEditViewModel _viewModel;

    public StudentEditPage(StudentEditViewModel viewModel)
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
