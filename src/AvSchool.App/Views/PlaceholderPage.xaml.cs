namespace AvSchool.App.Views;

public partial class PlaceholderPage : ContentPage
{
    public PlaceholderPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        TitleLabel.Text = Title;
    }
}
