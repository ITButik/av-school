using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Backup;

public partial class BackupRestorePage : ContentPage
{
    private readonly BackupRestoreViewModel _viewModel;

    public BackupRestorePage(BackupRestoreViewModel viewModel)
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
