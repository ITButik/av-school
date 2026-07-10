using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class ReportService : IReportService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPermissionService _permissionService;

    public ReportService(IDbContextFactory<AppDbContext> contextFactory, IPermissionService permissionService)
    {
        _contextFactory = contextFactory;
        _permissionService = permissionService;
    }

    public async Task<StudentListReport> GetStudentListReportAsync(int academicYearId, int? classGradeId, int? sectionId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ViewReports);

        await using var db = await _contextFactory.CreateDbContextAsync();

        var query =
            from record in db.StudentAcademicRecords
            where record.AcademicYearId == academicYearId
            join student in db.Students on record.StudentId equals student.Id
            select new { student, record };

        if (classGradeId is not null) query = query.Where(x => x.record.ClassGradeId == classGradeId);
        if (sectionId is not null) query = query.Where(x => x.record.SectionId == sectionId);

        var raw = await query
            .Select(x => new
            {
                x.student.AdmissionNumber,
                x.student.FirstName,
                x.student.LastName,
                x.student.Gender,
                x.student.IsHostelResident,
                x.student.Phone,
                x.student.FatherName,
                x.student.FatherPhone,
                x.student.AdmissionDate,
                ClassName = x.record.ClassGrade.Name,
                SectionName = x.record.Section != null ? x.record.Section.Name : null
            })
            .OrderBy(x => x.FirstName).ThenBy(x => x.LastName)
            .ToListAsync();

        var rows = raw.Select(x => new StudentListReportRow(
            x.AdmissionNumber, $"{x.FirstName} {x.LastName}".Trim(), x.Gender?.ToString(),
            x.SectionName is null ? x.ClassName : $"{x.ClassName}-{x.SectionName}",
            x.IsHostelResident, x.Phone, x.FatherName, x.FatherPhone, x.AdmissionDate)).ToList();

        var hostellers = rows.Count(r => r.IsHostelResident);
        return new StudentListReport(rows, rows.Count, hostellers, rows.Count - hostellers);
    }

    public async Task<FeeCollectionReport> GetFeeCollectionReportAsync(DateOnly fromDate, DateOnly toDate)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ViewFeeReports);

        await using var db = await _contextFactory.CreateDbContextAsync();

        var lines = await db.FeePaymentLines
            .Include(l => l.Receipt).ThenInclude(r => r.Student)
            .Include(l => l.StudentFeeCharge).ThenInclude(c => c!.FeeCategory)
            .Where(l => l.Receipt.PaymentDate >= fromDate && l.Receipt.PaymentDate <= toDate)
            .OrderByDescending(l => l.Receipt.PaymentDate)
            .ToListAsync();

        var yearIds = lines.Select(l => l.StudentFeeCharge!.StudentId).Distinct().ToList();
        var recordsByStudent = await db.StudentAcademicRecords
            .Include(r => r.ClassGrade)
            .Include(r => r.Section)
            .Where(r => yearIds.Contains(r.StudentId))
            .GroupBy(r => r.StudentId)
            .Select(g => g.OrderByDescending(r => r.AcademicYearId).First())
            .ToListAsync();
        var classLabelByStudent = recordsByStudent.ToDictionary(
            r => r.StudentId,
            r => r.Section is null ? r.ClassGrade.Name : $"{r.ClassGrade.Name}-{r.Section.Name}");

        var rows = lines.Select(l =>
        {
            var charge = l.StudentFeeCharge!;
            var categoryLabel = charge.FeeCategory?.Name ?? charge.CustomDescription ?? "Other";
            return new FeeCollectionReportRow(
                l.Receipt.ReceiptNumber, l.Receipt.PaymentDate, l.Receipt.Student.FullName,
                classLabelByStudent.GetValueOrDefault(charge.StudentId, string.Empty),
                categoryLabel, l.AmountPaid, l.Receipt.PaymentMode.ToString());
        }).ToList();

        return new FeeCollectionReport(rows, rows.Sum(r => r.Amount), rows.Count);
    }

    public async Task<PendingFeesReport> GetPendingFeesReportAsync(int academicYearId, int? classGradeId, int? sectionId, DateOnly asOfDate)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ViewFeeReports);

        await using var db = await _contextFactory.CreateDbContextAsync();

        var query =
            from record in db.StudentAcademicRecords
            where record.AcademicYearId == academicYearId
            join student in db.Students on record.StudentId equals student.Id
            select new { student, record };

        if (classGradeId is not null) query = query.Where(x => x.record.ClassGradeId == classGradeId);
        if (sectionId is not null) query = query.Where(x => x.record.SectionId == sectionId);

        var students = await query
            .Select(x => new
            {
                x.student.Id,
                x.student.AdmissionNumber,
                x.student.FirstName,
                x.student.LastName,
                ClassName = x.record.ClassGrade.Name,
                SectionName = x.record.Section != null ? x.record.Section.Name : null
            })
            .ToListAsync();

        var studentIds = students.Select(s => s.Id).ToList();
        var charges = await db.StudentFeeCharges
            .Include(c => c.FeeCategory)
            .Where(c => studentIds.Contains(c.StudentId) && !c.IsWaived && c.AmountPaid < c.AmountDue && c.DueDate <= asOfDate)
            .Select(c => new { c.StudentId, c.AmountDue, c.AmountPaid, IsHostelSpecific = c.FeeCategory != null && c.FeeCategory.IsHostelSpecific })
            .ToListAsync();

        var rows = new List<PendingFeesReportRow>();
        foreach (var student in students)
        {
            var studentCharges = charges.Where(c => c.StudentId == student.Id).ToList();
            if (studentCharges.Count == 0) continue;

            var hostelDue = studentCharges.Where(c => c.IsHostelSpecific).Sum(c => c.AmountDue - c.AmountPaid);
            var otherDue = studentCharges.Where(c => !c.IsHostelSpecific).Sum(c => c.AmountDue - c.AmountPaid);

            rows.Add(new PendingFeesReportRow(
                student.AdmissionNumber, $"{student.FirstName} {student.LastName}".Trim(),
                student.SectionName is null ? student.ClassName : $"{student.ClassName}-{student.SectionName}",
                hostelDue, otherDue));
        }

        return new PendingFeesReport(rows, rows.Count, rows.Sum(r => r.TotalDue));
    }

    public async Task<RoomOccupancyReport> GetRoomOccupancyReportAsync(int? floor)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ViewHostel);

        await using var db = await _contextFactory.CreateDbContextAsync();

        var roomsQuery = db.Rooms.AsQueryable();
        if (floor is not null) roomsQuery = roomsQuery.Where(r => r.Floor == floor);
        var rooms = await roomsQuery.OrderBy(r => r.Floor).ThenBy(r => r.RoomNumber).ToListAsync();

        var allotments = await db.HostelAllotments
            .Include(a => a.Student)
            .Where(a => a.VacateDate == null)
            .ToListAsync();

        var rows = rooms.Select(room =>
        {
            var occupants = allotments.Where(a => a.RoomId == room.Id).Select(a => a.Student.FullName).ToList();
            return new RoomOccupancyReportRow(room.RoomNumber, room.Floor, room.BedCapacity, occupants.Count, room.BedCapacity - occupants.Count, occupants);
        }).ToList();

        return new RoomOccupancyReport(rows, rows.Sum(r => r.Capacity), rows.Sum(r => r.Occupied));
    }

    public async Task<HostelAllotmentsReport> GetHostelAllotmentsReportAsync(int? floor)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ViewHostel);

        await using var db = await _contextFactory.CreateDbContextAsync();

        var query = db.HostelAllotments
            .Include(a => a.Student)
            .Include(a => a.Room)
            .Where(a => a.VacateDate == null);

        if (floor is not null) query = query.Where(a => a.Room.Floor == floor);

        var allotments = await query.OrderBy(a => a.Room.Floor).ThenBy(a => a.Room.RoomNumber).ToListAsync();
        var studentIds = allotments.Select(a => a.StudentId).ToList();

        var recordsByStudent = await db.StudentAcademicRecords
            .Include(r => r.ClassGrade)
            .Include(r => r.Section)
            .Where(r => studentIds.Contains(r.StudentId))
            .GroupBy(r => r.StudentId)
            .Select(g => g.OrderByDescending(r => r.AcademicYearId).First())
            .ToListAsync();
        var classLabelByStudent = recordsByStudent.ToDictionary(
            r => r.StudentId,
            r => r.Section is null ? r.ClassGrade.Name : $"{r.ClassGrade.Name}-{r.Section.Name}");

        var rows = allotments.Select(a => new HostelAllotmentsReportRow(
            a.Room.RoomNumber, a.BedNumber, a.Student.FullName, a.Student.AdmissionNumber,
            classLabelByStudent.GetValueOrDefault(a.StudentId, string.Empty), a.AllotmentDate)).ToList();

        return new HostelAllotmentsReport(rows, rows.Count);
    }
}
