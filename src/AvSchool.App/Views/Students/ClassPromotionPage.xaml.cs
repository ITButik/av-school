using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Students;

public partial class ClassPromotionPage : ContentPage
{
    private readonly ClassPromotionViewModel _viewModel;

    public ClassPromotionPage(ClassPromotionViewModel viewModel)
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
