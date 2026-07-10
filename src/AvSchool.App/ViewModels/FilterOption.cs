namespace AvSchool.App.ViewModels;

/// <summary>A picker option where Id == null represents "All" — used for report filters that are
/// optional (class/section/floor), where the underlying entity type has no natural "any" value.</summary>
public record FilterOption(int? Id, string Name);
