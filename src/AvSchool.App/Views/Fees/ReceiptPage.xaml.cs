using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Fees;

public partial class ReceiptPage : ContentPage
{
    private readonly ReceiptViewModel _viewModel;

    public ReceiptPage(ReceiptViewModel viewModel)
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
