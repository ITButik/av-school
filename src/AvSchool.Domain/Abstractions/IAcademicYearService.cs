using AvSchool.Domain.Entities;

namespace AvSchool.Domain.Abstractions;

public interface IAcademicYearService
{
    Task<AcademicYear?> GetCurrentAsync();
    Task<List<AcademicYear>> GetAllAsync();

    /// <summary>Creates a year and seeds its durable receipt/admission sequence counters in the same
    /// transaction, so they exist from the moment the year exists.</summary>
    Task<AcademicYear> CreateAsync(string name, DateOnly start, DateOnly end, bool setCurrent);

    /// <summary>Unsets IsCurrent on every other year in the same transaction.</summary>
    Task SetCurrentAsync(int academicYearId);
}
