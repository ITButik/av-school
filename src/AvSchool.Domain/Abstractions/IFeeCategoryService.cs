using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Abstractions;

public interface IFeeCategoryService
{
    Task<List<FeeCategory>> GetAllAsync();
    Task<FeeCategory> CreateAsync(string name, FeeRecurrence recurrence, bool isHostelSpecific);
    Task UpdateAsync(int feeCategoryId, string name, FeeRecurrence recurrence, bool isHostelSpecific, bool isActive);

    /// <summary>Throws if any student has ever been assigned or charged this category — deleting it
    /// would silently orphan that financial history. Removes the category's rate-card rows for every
    /// year first.</summary>
    Task DeleteAsync(int feeCategoryId);
}
