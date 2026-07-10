using CommunityToolkit.Mvvm.ComponentModel;

namespace AvSchool.App.ViewModels;

public partial class FeeAssignmentRow : ObservableObject
{
    public int FeeCategoryId { get; init; }
    public string Name { get; init; } = string.Empty;

    [ObservableProperty] private string _amountText = string.Empty;
}
