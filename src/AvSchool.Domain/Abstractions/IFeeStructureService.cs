using AvSchool.Domain.Entities;

namespace AvSchool.Domain.Abstractions;

public interface IFeeStructureService
{
    /// <summary>All rate-card rows for the year, each with FeeCategory and (if class-specific) ClassGrade loaded.</summary>
    Task<List<FeeStructure>> GetForYearAsync(int academicYearId);

    /// <summary>Creates or updates the rate for a category/year/class combination (null classGradeId means
    /// "all classes"). Throws if the category+year is locked (FR-17).</summary>
    Task SetRateAsync(int feeCategoryId, int academicYearId, int? classGradeId, decimal amount, int dueDayOfMonth);

    /// <summary>True once any payment has been recorded against this category for this year — computed
    /// live via EXISTS, never a stored flag that could go stale.</summary>
    Task<bool> IsLockedAsync(int feeCategoryId, int academicYearId);

    /// <summary>The rate that applies to a given class: the class-specific override if one exists,
    /// otherwise the all-classes rate, otherwise null (no rate configured).</summary>
    Task<decimal?> GetApplicableRateAsync(int feeCategoryId, int academicYearId, int classGradeId);

    /// <summary>Removes a single rate-card row (a category's all-classes rate, or one class override).
    /// Throws if the category+year is locked.</summary>
    Task DeleteRateAsync(int feeCategoryId, int academicYearId, int? classGradeId);

    /// <summary>Copies every rate-card row from one year into another, skipping any category/class
    /// combination that already has a rate in the destination year (never overwrites).</summary>
    Task<int> CopyFromYearAsync(int fromAcademicYearId, int toAcademicYearId);
}
