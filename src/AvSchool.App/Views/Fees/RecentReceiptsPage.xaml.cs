using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Fees;

public partial class RecentReceiptsPage : ContentPage
{
    private readonly RecentReceiptsViewModel _viewModel;

    public RecentReceiptsPage(RecentReceiptsViewModel viewModel)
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
