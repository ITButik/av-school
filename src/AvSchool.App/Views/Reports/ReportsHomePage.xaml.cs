using AvSchool.App.ViewModels;

namespace AvSchool.App.Views.Reports;

public partial class ReportsHomePage : ContentPage
{
    public ReportsHomePage(ReportsHomeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
