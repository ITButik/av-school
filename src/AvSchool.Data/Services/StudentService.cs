using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class StudentService : IStudentService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPermissionService _permissionService;
    private readonly IAuditLogService _auditLogService;

    public StudentService(IDbContextFactory<AppDbContext> contextFactory, IPermissionService permissionService, IAuditLogService auditLogService)
    {
        _contextFactory = contextFactory;
        _permissionService = permissionService;
        _auditLogService = auditLogService;
    }

    public async Task<List<StudentListItem>> SearchAsync(int academicYearId, string? searchText, StudentFilter filter, int? classGradeId = null)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ViewStudents);

        await using var db = await _contextFactory.CreateDbContextAsync();

        var query =
            from record in db.StudentAcademicRecords
            where record.AcademicYearId == academicYearId
            join student in db.Students on record.StudentId equals student.Id
            select new { student, record };

        if (classGradeId is not null)
            query = query.Where(x => x.record.ClassGradeId == classGradeId);

        query = filter switch
        {
            StudentFilter.Active => query.Where(x => x.student.IsActive),
            StudentFilter.Inactive => query.Where(x => !x.student.IsActive),
            StudentFilter.HostelResidents => query.Where(x => x.student.IsHostelResident),
            StudentFilter.DayScholars => query.Where(x => !x.student.IsHostelResident),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var term = searchText.Trim();
            query = query.Where(x =>
                x.student.FirstName.Contains(term) ||
                x.student.LastName.Contains(term) ||
                x.student.AdmissionNumber.Contains(term));
        }

        var rows = await query
            .Select(x => new
            {
                x.student.Id,
                x.student.AdmissionNumber,
                x.student.FirstName,
                x.student.LastName,
                x.student.IsHostelResident,
                x.student.IsActive,
                x.student.Phone,
                x.student.FatherName,
                x.student.FatherPhone,
                x.student.AdmissionDate,
                ClassName = x.record.ClassGrade.Name,
                SectionName = x.record.Section != null ? x.record.Section.Name : null
            })
            .OrderBy(x => x.FirstName).ThenBy(x => x.LastName)
            .ToListAsync();

        return rows.Select(x => new StudentListItem(
            x.Id, x.AdmissionNumber, $"{x.FirstName} {x.LastName}".Trim(),
            x.SectionName is null ? x.ClassName : $"{x.ClassName}-{x.SectionName}",
            x.IsHostelResident, x.IsActive, x.Phone, x.FatherName, x.FatherPhone, x.AdmissionDate)).ToList();
    }

    public async Task<Student?> GetDetailAsync(int studentId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ViewStudents);

        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.Students
            .Include(s => s.AdmissionAcademicYear)
            .Include(s => s.AcademicRecords).ThenInclude(r => r.ClassGrade)
            .Include(s => s.AcademicRecords).ThenInclude(r => r.Section)
            .Include(s => s.AcademicRecords).ThenInclude(r => r.AcademicYear)
            .Include(s => s.FeeAssignments).ThenInclude(f => f.FeeCategory)
            .Include(s => s.HostelAllotments).ThenInclude(a => a.Room)
            .FirstOrDefaultAsync(s => s.Id == studentId);
    }

    public async Task<Student> AdmitAsync(AdmissionRequest request)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageAdmissions);

        await using var db = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        var academicYear = await db.AcademicYears.FindAsync(request.AcademicYearId)
            ?? throw new InvalidOperationException("Academic year not found.");

        var counter = await db.AdmissionNumberSequenceCounters.FindAsync(request.AcademicYearId)
            ?? throw new InvalidOperationException("Admission number counter missing for this academic year.");
        counter.LastAdmissionNumber++;
        var admissionNumber = $"STU-{academicYear.StartDate.Year}-{counter.LastAdmissionNumber:D3}";

        var student = new Student
        {
            AdmissionNumber = admissionNumber,
            AdmissionDate = request.AdmissionDate,
            AdmissionAcademicYearId = request.AcademicYearId,
            FirstName = request.FirstName,
            LastName = request.LastName,
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            BloodGroup = request.BloodGroup,
            Religion = request.Religion,
            Category = request.Category,
            GovernmentIdNumber = request.GovernmentIdNumber,
            Phone = request.Phone,
            Email = request.Email,
            PreviousSchoolAttended = request.PreviousSchoolAttended,
            FatherName = request.FatherName,
            FatherPhone = request.FatherPhone,
            FatherOccupation = request.FatherOccupation,
            MotherName = request.MotherName,
            MotherPhone = request.MotherPhone,
            EmergencyContactPhone = request.EmergencyContactPhone,
            AddressLine = request.AddressLine,
            City = request.City,
            State = request.State,
            PinCode = request.PinCode,
            IsHostelResident = request.IsHostelResident,
            IsActive = true
        };
        db.Students.Add(student);
        await db.SaveChangesAsync();

        db.StudentAcademicRecords.Add(new StudentAcademicRecord
        {
            StudentId = student.Id,
            AcademicYearId = request.AcademicYearId,
            ClassGradeId = request.ClassGradeId,
            SectionId = request.SectionId,
            RollNumber = request.RollNumber
        });

        foreach (var fee in request.FeeAssignments)
        {
            db.StudentFeeAssignments.Add(new StudentFeeAssignment
            {
                StudentId = student.Id,
                AcademicYearId = request.AcademicYearId,
                FeeCategoryId = fee.FeeCategoryId,
                MonthlyAmount = fee.MonthlyAmount
            });
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        await _auditLogService.LogAsync(AuditActionType.StudentAdmitted, $"Admitted {student.FullName} ({admissionNumber}).", nameof(Student), student.Id);
        return student;
    }

    public async Task UpdateAsync(int studentId, AdmissionRequest request)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageAdmissions);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var student = await db.Students.FindAsync(studentId) ?? throw new InvalidOperationException("Student not found.");

        student.FirstName = request.FirstName;
        student.LastName = request.LastName;
        student.DateOfBirth = request.DateOfBirth;
        student.Gender = request.Gender;
        student.BloodGroup = request.BloodGroup;
        student.Religion = request.Religion;
        student.Category = request.Category;
        student.GovernmentIdNumber = request.GovernmentIdNumber;
        student.Phone = request.Phone;
        student.Email = request.Email;
        student.PreviousSchoolAttended = request.PreviousSchoolAttended;
        student.FatherName = request.FatherName;
        student.FatherPhone = request.FatherPhone;
        student.FatherOccupation = request.FatherOccupation;
        student.MotherName = request.MotherName;
        student.MotherPhone = request.MotherPhone;
        student.EmergencyContactPhone = request.EmergencyContactPhone;
        student.AddressLine = request.AddressLine;
        student.City = request.City;
        student.State = request.State;
        student.PinCode = request.PinCode;
        student.IsHostelResident = request.IsHostelResident;

        var record = await db.StudentAcademicRecords
            .FirstOrDefaultAsync(r => r.StudentId == studentId && r.AcademicYearId == request.AcademicYearId);
        if (record is not null)
        {
            record.ClassGradeId = request.ClassGradeId;
            record.SectionId = request.SectionId;
            record.RollNumber = request.RollNumber;
        }

        await db.SaveChangesAsync();
    }

    public async Task DeactivateAsync(int studentId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageAdmissions);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var student = await db.Students.FindAsync(studentId) ?? throw new InvalidOperationException("Student not found.");
        student.IsActive = false;
        await db.SaveChangesAsync();

        await _auditLogService.LogAsync(AuditActionType.StudentDeactivated, $"Deactivated {student.FullName} ({student.AdmissionNumber}).", nameof(Student), student.Id);
    }

    public async Task ReactivateAsync(int studentId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageAdmissions);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var student = await db.Students.FindAsync(studentId) ?? throw new InvalidOperationException("Student not found.");
        student.IsActive = true;
        await db.SaveChangesAsync();

        await _auditLogService.LogAsync(AuditActionType.StudentReactivated, $"Reactivated {student.FullName} ({student.AdmissionNumber}).", nameof(Student), student.Id);
    }

    public async Task IssueTcAsync(int studentId, DateOnly tcDate)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.IssueTc);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var student = await db.Students.FindAsync(studentId) ?? throw new InvalidOperationException("Student not found.");
        student.TcIssuedDate = tcDate;
        student.IsActive = false;
        await db.SaveChangesAsync();

        await _auditLogService.LogAsync(AuditActionType.TcIssued, $"Issued TC to {student.FullName} ({student.AdmissionNumber}).", nameof(Student), student.Id);
    }

    public async Task PromoteClassAsync(List<int> studentIds, int toAcademicYearId, int toClassGradeId, int? toSectionId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.PromoteClass);

        await using var db = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        foreach (var studentId in studentIds)
        {
            var priorRecord = await db.StudentAcademicRecords
                .Where(r => r.StudentId == studentId)
                .OrderByDescending(r => r.AcademicYearId)
                .FirstOrDefaultAsync();

            db.StudentAcademicRecords.Add(new StudentAcademicRecord
            {
                StudentId = studentId,
                AcademicYearId = toAcademicYearId,
                ClassGradeId = toClassGradeId,
                SectionId = toSectionId,
                RollNumber = priorRecord?.RollNumber,
                PromotedFromRecordId = priorRecord?.Id
            });
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        await _auditLogService.LogAsync(AuditActionType.ClassPromotion, $"Promoted {studentIds.Count} student(s) to class {toClassGradeId} for academic year {toAcademicYearId}.");
    }
}
