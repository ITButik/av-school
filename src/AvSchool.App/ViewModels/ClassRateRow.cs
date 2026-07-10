using CommunityToolkit.Mvvm.ComponentModel;

namespace AvSchool.App.ViewModels;

public partial class ClassRateRow : ObservableObject
{
    /// <summary>Null represents the "All classes" row.</summary>
    public int? ClassGradeId { get; init; }
    public string ClassName { get; init; } = string.Empty;

    [ObservableProperty] private string _amountText = string.Empty;
    [ObservableProperty] private string _dueDayText = "10";
}
