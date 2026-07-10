using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Students;

public partial class AdmissionPage : ContentPage
{
    private readonly AdmissionViewModel _viewModel;

    public AdmissionPage(AdmissionViewModel viewModel)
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
