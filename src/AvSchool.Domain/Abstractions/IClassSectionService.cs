using AvSchool.Domain.Entities;

namespace AvSchool.Domain.Abstractions;

public interface IClassSectionService
{
    /// <summary>Classes for the year, each with its Sections populated.</summary>
    Task<List<ClassGrade>> GetClassesAsync(int academicYearId);

    Task<ClassGrade> AddClassAsync(int academicYearId, string name);
    Task RenameClassAsync(int classGradeId, string name);

    Task<Section> AddSectionAsync(int classGradeId, string name);
    Task RenameSectionAsync(int sectionId, string name);
}
