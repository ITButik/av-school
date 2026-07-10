using AvSchool.Domain.Entities;

namespace AvSchool.Domain.Abstractions;

public interface IClassSectionService
{
    /// <summary>Classes for the year, each with its Sections populated.</summary>
    Task<List<ClassGrade>> GetClassesAsync(int academicYearId);

    Task<ClassGrade> AddClassAsync(int academicYearId, string name);
    Task RenameClassAsync(int classGradeId, string name);

    /// <summary>Throws if any student has an academic record in this class (any year).</summary>
    Task DeleteClassAsync(int classGradeId);

    Task<Section> AddSectionAsync(int classGradeId, string name);
    Task RenameSectionAsync(int sectionId, string name);

    /// <summary>Throws if any student has an academic record in this section.</summary>
    Task DeleteSectionAsync(int sectionId);
}
