using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Entities;

public class Student
{
    public int Id { get; set; }

    public string AdmissionNumber { get; set; } = string.Empty;
    public DateOnly AdmissionDate { get; set; }
    public int AdmissionAcademicYearId { get; set; }
    public AcademicYear AdmissionAcademicYear { get; set; } = null!;

    // Personal details
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }
    public Gender? Gender { get; set; }
    public string? BloodGroup { get; set; }
    public string? Religion { get; set; }
    public StudentCategory? Category { get; set; }
    public string? GovernmentIdNumber { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? PreviousSchoolAttended { get; set; }

    // Parent / guardian & address
    public string? FatherName { get; set; }
    public string? FatherPhone { get; set; }
    public string? FatherOccupation { get; set; }
    public string? MotherName { get; set; }
    public string? MotherPhone { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }

    public bool IsHostelResident { get; set; }
    public bool IsActive { get; set; } = true;
    public DateOnly? TcIssuedDate { get; set; }
    public string? Notes { get; set; }

    public List<StudentAcademicRecord> AcademicRecords { get; set; } = [];
    public List<StudentFeeAssignment> FeeAssignments { get; set; } = [];
    public List<HostelAllotment> HostelAllotments { get; set; } = [];

    public string FullName => $"{FirstName} {LastName}".Trim();
}
