using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Settings;

public partial class SchoolSettingsPage : ContentPage
{
    private readonly SchoolSettingsViewModel _viewModel;

    public SchoolSettingsPage(SchoolSettingsViewModel viewModel)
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
