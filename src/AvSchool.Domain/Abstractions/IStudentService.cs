using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Abstractions;

public record AdmissionFeeAssignment(int FeeCategoryId, decimal MonthlyAmount);

public record AdmissionRequest(
    string FirstName,
    string LastName,
    DateOnly? DateOfBirth,
    Gender? Gender,
    string? BloodGroup,
    string? Religion,
    StudentCategory? Category,
    string? GovernmentIdNumber,
    string? Phone,
    string? Email,
    string? PreviousSchoolAttended,
    string? FatherName,
    string? FatherPhone,
    string? FatherOccupation,
    string? MotherName,
    string? MotherPhone,
    string? EmergencyContactPhone,
    string? AddressLine,
    string? City,
    string? State,
    string? PinCode,
    int AcademicYearId,
    int ClassGradeId,
    int? SectionId,
    string? RollNumber,
    DateOnly AdmissionDate,
    bool IsHostelResident,
    List<AdmissionFeeAssignment> FeeAssignments);

public record StudentListItem(
    int Id,
    string AdmissionNumber,
    string FullName,
    string ClassSectionLabel,
    bool IsHostelResident,
    bool IsActive,
    string? Phone,
    string? FatherName,
    string? FatherPhone,
    DateOnly AdmissionDate);

public interface IStudentService
{
    Task<List<StudentListItem>> SearchAsync(int academicYearId, string? searchText, StudentFilter filter, int? classGradeId = null);

    /// <summary>Full entity graph: personal/parent fields, current-year academic record, fee assignments,
    /// active hostel allotment if any.</summary>
    Task<Student?> GetDetailAsync(int studentId);

    Task<Student> AdmitAsync(AdmissionRequest request);

    Task UpdateAsync(int studentId, AdmissionRequest request);

    Task DeactivateAsync(int studentId);
    Task ReactivateAsync(int studentId);
    Task IssueTcAsync(int studentId, DateOnly tcDate);

    /// <summary>Bulk-promotes the given students into a class/section for a new academic year, inserting a
    /// new StudentAcademicRecord per student without mutating their prior-year record (FR-13).</summary>
    Task PromoteClassAsync(List<int> studentIds, int toAcademicYearId, int toClassGradeId, int? toSectionId);
}
