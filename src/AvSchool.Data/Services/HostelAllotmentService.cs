using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class HostelAllotmentService : IHostelAllotmentService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPermissionService _permissionService;
    private readonly IAuditLogService _auditLogService;
    private readonly ICurrentUserService _currentUserService;

    public HostelAllotmentService(
        IDbContextFactory<AppDbContext> contextFactory,
        IPermissionService permissionService,
        IAuditLogService auditLogService,
        ICurrentUserService currentUserService)
    {
        _contextFactory = contextFactory;
        _permissionService = permissionService;
        _auditLogService = auditLogService;
        _currentUserService = currentUserService;
    }

    public async Task<HostelAllotment?> GetActiveAllotmentAsync(int studentId)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.HostelAllotments
            .Include(a => a.Room)
            .FirstOrDefaultAsync(a => a.StudentId == studentId && a.VacateDate == null);
    }

    public async Task<List<HostelAllotment>> GetActiveAllotmentsAsync(int? floor = null, int? roomId = null)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();

        var query = db.HostelAllotments
            .Include(a => a.Student)
            .Include(a => a.Room)
            .Where(a => a.VacateDate == null);

        if (floor is not null) query = query.Where(a => a.Room.Floor == floor);
        if (roomId is not null) query = query.Where(a => a.RoomId == roomId);

        return await query.OrderBy(a => a.Room.Floor).ThenBy(a => a.Room.RoomNumber).ToListAsync();
    }

    public async Task<AllotmentResult> AllotAsync(int studentId, int roomId, int? bedNumber, bool confirmTransfer, DateOnly allotmentDate)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.AllotHostel);

        await using var db = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        var room = await db.Rooms.FindAsync(roomId) ?? throw new InvalidOperationException("Room not found.");
        if (!room.IsActive)
            throw new InvalidOperationException("This room is inactive and can't be allotted.");

        var occupiedBeds = await db.HostelAllotments.CountAsync(a => a.RoomId == roomId && a.VacateDate == null);
        if (occupiedBeds >= room.BedCapacity)
            throw new InvalidOperationException("This room is at full capacity.");

        if (bedNumber is not null)
        {
            var bedTaken = await db.HostelAllotments.AnyAsync(a => a.RoomId == roomId && a.BedNumber == bedNumber && a.VacateDate == null);
            if (bedTaken)
                throw new InvalidOperationException($"Bed {bedNumber} is already occupied.");
        }

        var existing = await db.HostelAllotments
            .Include(a => a.Room)
            .FirstOrDefaultAsync(a => a.StudentId == studentId && a.VacateDate == null);

        if (existing is not null && !confirmTransfer)
            return new AllotmentResult(true, existing, null);

        var currentUserId = _currentUserService.CurrentUser?.Id
            ?? throw new UnauthorizedAccessException("No user is logged in.");

        if (existing is not null)
            existing.VacateDate = allotmentDate;

        var newAllotment = new HostelAllotment
        {
            StudentId = studentId,
            RoomId = roomId,
            BedNumber = bedNumber,
            AllotmentDate = allotmentDate,
            CreatedByUserId = currentUserId
        };
        db.HostelAllotments.Add(newAllotment);

        // Keep Student.IsHostelResident in sync with actual allotment state — otherwise fee
        // materialization (which checks this flag) and the student profile UI would both go stale.
        var student = await db.Students.FindAsync(studentId) ?? throw new InvalidOperationException("Student not found.");
        student.IsHostelResident = true;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        var actionType = existing is not null ? AuditActionType.HostelTransferred : AuditActionType.HostelAllotted;
        await _auditLogService.LogAsync(actionType, $"Room {room.RoomNumber}" + (bedNumber is not null ? $" bed {bedNumber}" : string.Empty) + $" allotted to student #{studentId}.", nameof(HostelAllotment), newAllotment.Id);

        return new AllotmentResult(false, existing, newAllotment);
    }

    public async Task VacateAsync(int studentId, DateOnly vacateDate)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.AllotHostel);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var active = await db.HostelAllotments.FirstOrDefaultAsync(a => a.StudentId == studentId && a.VacateDate == null)
            ?? throw new InvalidOperationException("This student has no active hostel allotment.");

        active.VacateDate = vacateDate;

        var student = await db.Students.FindAsync(studentId) ?? throw new InvalidOperationException("Student not found.");
        student.IsHostelResident = false;

        await db.SaveChangesAsync();

        await _auditLogService.LogAsync(AuditActionType.HostelVacated, $"Student #{studentId} vacated their room.", nameof(HostelAllotment), active.Id);
    }

    public async Task<HostelDashboardSummary> GetDashboardSummaryAsync()
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ViewHostel);

        await using var db = await _contextFactory.CreateDbContextAsync();

        var activeRooms = await db.Rooms.Where(r => r.IsActive).ToListAsync();
        var totalRooms = activeRooms.Count;
        var totalBeds = activeRooms.Sum(r => r.BedCapacity);

        var occupiedBeds = await db.HostelAllotments.CountAsync(a => a.VacateDate == null);
        var vacantBeds = Math.Max(0, totalBeds - occupiedBeds);

        var pendingCharges = await db.StudentFeeCharges
            .Where(c => !c.IsWaived && c.AmountPaid < c.AmountDue && c.FeeCategory!.IsHostelSpecific)
            .Select(c => new { c.AmountDue, c.AmountPaid })
            .ToListAsync();
        var hostelFeesPending = pendingCharges.Sum(c => c.AmountDue - c.AmountPaid);

        return new HostelDashboardSummary(totalRooms, occupiedBeds, vacantBeds, hostelFeesPending);
    }
}
