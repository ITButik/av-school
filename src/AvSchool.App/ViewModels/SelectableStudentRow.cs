using AvSchool.Domain.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvSchool.App.ViewModels;

public partial class SelectableStudentRow : ObservableObject
{
    public StudentListItem Item { get; }
    [ObservableProperty] private bool _isSelected;

    public SelectableStudentRow(StudentListItem item) => Item = item;
}
