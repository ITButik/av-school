using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class FeeCollectionService : IFeeCollectionService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPermissionService _permissionService;
    private readonly IAuditLogService _auditLogService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IClock _clock;

    public FeeCollectionService(
        IDbContextFactory<AppDbContext> contextFactory,
        IPermissionService permissionService,
        IAuditLogService auditLogService,
        ICurrentUserService currentUserService,
        IClock clock)
    {
        _contextFactory = contextFactory;
        _permissionService = permissionService;
        _auditLogService = auditLogService;
        _currentUserService = currentUserService;
        _clock = clock;
    }

    public async Task<List<StudentFeeCharge>> GetOutstandingChargesAsync(int studentId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.CollectFees);

        await MaterializeCurrentYearChargesAsync(studentId);

        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.StudentFeeCharges
            .Include(c => c.FeeCategory)
            .Where(c => c.StudentId == studentId && !c.IsWaived && c.AmountPaid < c.AmountDue)
            .OrderBy(c => c.DueDate)
            .ToListAsync();
    }

    private async Task MaterializeCurrentYearChargesAsync(int studentId)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();

        var currentYear = await db.AcademicYears.FirstOrDefaultAsync(y => y.IsCurrent);
        if (currentYear is null) return;

        var student = await db.Students
            .Include(s => s.AcademicRecords)
            .Include(s => s.FeeAssignments)
            .FirstOrDefaultAsync(s => s.Id == studentId);
        if (student is null) return;

        var record = student.AcademicRecords.FirstOrDefault(r => r.AcademicYearId == currentYear.Id)
            ?? student.AcademicRecords.OrderByDescending(r => r.AcademicYearId).FirstOrDefault();
        if (record is null) return; // no placement in any year yet — nothing to charge

        var categories = await db.FeeCategories.Where(c => c.IsActive).ToListAsync();
        var yearStructures = await db.FeeStructures.Where(f => f.AcademicYearId == currentYear.Id && f.IsActive).ToListAsync();
        var existingCharges = await db.StudentFeeCharges
            .Where(c => c.StudentId == studentId && c.FeeCategoryId != null)
            .Select(c => new { c.FeeCategoryId, c.ChargeMonth })
            .ToListAsync();

        var today = _clock.Today;
        var periodStart = student.AdmissionDate > currentYear.StartDate ? student.AdmissionDate : currentYear.StartDate;
        var periodEnd = today < currentYear.EndDate ? today : currentYear.EndDate;

        foreach (var category in categories)
        {
            if (category.IsHostelSpecific && !student.IsHostelResident) continue;

            var assignment = student.FeeAssignments.FirstOrDefault(a => a.AcademicYearId == currentYear.Id && a.FeeCategoryId == category.Id);
            var classSpecific = yearStructures.FirstOrDefault(f => f.FeeCategoryId == category.Id && f.ClassGradeId == record.ClassGradeId);
            var allClasses = yearStructures.FirstOrDefault(f => f.FeeCategoryId == category.Id && f.ClassGradeId == null);
            var structureForDueDay = classSpecific ?? allClasses;

            var amount = assignment?.MonthlyAmount ?? classSpecific?.Amount ?? allClasses?.Amount;
            if (amount is null) continue; // nothing configured for this category — not applicable

            var dueDay = structureForDueDay?.DueDayOfMonth ?? 10;

            if (category.Recurrence == FeeRecurrence.OneTime)
            {
                var alreadyCharged = existingCharges.Any(c => c.FeeCategoryId == category.Id && c.ChargeMonth == null);
                if (alreadyCharged) continue;

                db.StudentFeeCharges.Add(new StudentFeeCharge
                {
                    StudentId = studentId,
                    AcademicYearId = currentYear.Id,
                    FeeCategoryId = category.Id,
                    ChargeMonth = null,
                    DueDate = SafeDueDate(currentYear.StartDate, dueDay),
                    AmountDue = amount.Value
                });
                continue;
            }

            for (var month = new DateOnly(periodStart.Year, periodStart.Month, 1); month <= periodEnd; month = month.AddMonths(1))
            {
                var alreadyCharged = existingCharges.Any(c => c.FeeCategoryId == category.Id && c.ChargeMonth == month);
                if (alreadyCharged) continue;

                db.StudentFeeCharges.Add(new StudentFeeCharge
                {
                    StudentId = studentId,
                    AcademicYearId = currentYear.Id,
                    FeeCategoryId = category.Id,
                    ChargeMonth = month,
                    DueDate = SafeDueDate(month, dueDay),
                    AmountDue = amount.Value
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static DateOnly SafeDueDate(DateOnly month, int dueDay)
    {
        var daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);
        return new DateOnly(month.Year, month.Month, Math.Min(dueDay, daysInMonth));
    }

    public async Task<StudentFeeCharge> AddCustomChargeAsync(int studentId, string description, decimal amount, DateOnly dueDate)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.CollectFees);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var currentYear = await db.AcademicYears.FirstOrDefaultAsync(y => y.IsCurrent)
            ?? throw new InvalidOperationException("No current academic year is set up.");

        var charge = new StudentFeeCharge
        {
            StudentId = studentId,
            AcademicYearId = currentYear.Id,
            FeeCategoryId = null,
            CustomDescription = description,
            ChargeMonth = null,
            DueDate = dueDate,
            AmountDue = amount
        };
        db.StudentFeeCharges.Add(charge);
        await db.SaveChangesAsync();
        return charge;
    }

    public async Task<Receipt> RecordPaymentAsync(FeePaymentRequest request)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.CollectFees);

        if (request.Lines.Count == 0)
            throw new InvalidOperationException("A payment must include at least one fee line.");
        if (request.Lines.Any(l => l.Amount <= 0))
            throw new InvalidOperationException("Each payment line must be greater than zero.");

        await using var db = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        var currentYear = await db.AcademicYears.FirstOrDefaultAsync(y => y.IsCurrent)
            ?? throw new InvalidOperationException("No current academic year is set up.");

        var counter = await db.ReceiptSequenceCounters.FirstOrDefaultAsync(c => c.AcademicYearId == currentYear.Id)
            ?? throw new InvalidOperationException("Receipt sequence counter missing for this academic year.");
        counter.LastReceiptNumber++;
        var receiptNumber = $"{currentYear.Name}/{counter.LastReceiptNumber:D5}";

        var collectedByUserId = _currentUserService.CurrentUser?.Id
            ?? throw new UnauthorizedAccessException("No user is logged in.");

        var receipt = new Receipt
        {
            ReceiptNumber = receiptNumber,
            AcademicYearId = currentYear.Id,
            StudentId = request.StudentId,
            PaymentDate = request.PaymentDate,
            PaymentMode = request.PaymentMode,
            ReferenceNumber = request.ReferenceNumber,
            ChequeNumber = request.ChequeNumber,
            BankName = request.BankName,
            Notes = request.Notes,
            CollectedByUserId = collectedByUserId,
            CreatedAtUtc = _clock.UtcNow
        };
        db.Receipts.Add(receipt);
        await db.SaveChangesAsync(); // assigns receipt.Id

        decimal total = 0;
        foreach (var line in request.Lines)
        {
            var charge = await db.StudentFeeCharges.FirstOrDefaultAsync(c => c.Id == line.StudentFeeChargeId && c.StudentId == request.StudentId)
                ?? throw new InvalidOperationException("A selected fee charge could not be found for this student.");

            var remaining = charge.AmountDue - charge.AmountPaid;
            var amountToApply = Math.Min(line.Amount, remaining);
            if (amountToApply <= 0) continue;

            charge.AmountPaid += amountToApply;
            db.FeePaymentLines.Add(new FeePaymentLine
            {
                ReceiptId = receipt.Id,
                StudentFeeChargeId = charge.Id,
                AmountPaid = amountToApply
            });
            total += amountToApply;
        }

        receipt.TotalAmount = total;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        await _auditLogService.LogAsync(AuditActionType.FeeCollected,
            $"Collected {receiptNumber} — ₹{total:N0} for student #{request.StudentId}.", nameof(Receipt), receipt.Id);

        return await GetReceiptAsync(receipt.Id) ?? receipt;
    }

    public async Task<Receipt?> GetReceiptAsync(int receiptId)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.Receipts
            .Include(r => r.Student)
            .Include(r => r.CollectedByUser)
            .Include(r => r.PaymentLines).ThenInclude(l => l.StudentFeeCharge).ThenInclude(c => c!.FeeCategory)
            .FirstOrDefaultAsync(r => r.Id == receiptId);
    }

    public async Task<List<Receipt>> GetRecentReceiptsAsync(int take = 20)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.Receipts
            .Include(r => r.Student)
            .Include(r => r.PaymentLines).ThenInclude(l => l.StudentFeeCharge).ThenInclude(c => c!.FeeCategory)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(take)
            .ToListAsync();
    }

    public async Task<List<Receipt>> SearchReceiptsAsync(ReceiptFilter filter)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();

        var query = db.Receipts
            .Include(r => r.Student)
            .Include(r => r.PaymentLines).ThenInclude(l => l.StudentFeeCharge).ThenInclude(c => c!.FeeCategory)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.SearchText))
        {
            var term = filter.SearchText.Trim();
            query = query.Where(r =>
                r.Student.FirstName.Contains(term) ||
                r.Student.LastName.Contains(term) ||
                r.Student.AdmissionNumber.Contains(term));
        }

        if (filter.FromDate is not null) query = query.Where(r => r.PaymentDate >= filter.FromDate);
        if (filter.ToDate is not null) query = query.Where(r => r.PaymentDate <= filter.ToDate);

        if (filter.FeeCategoryId is not null)
            query = query.Where(r => r.PaymentLines.Any(l => l.StudentFeeCharge!.FeeCategoryId == filter.FeeCategoryId));

        if (filter.ClassGradeId is not null)
        {
            var studentIdsInClass = db.StudentAcademicRecords
                .Where(rec => rec.ClassGradeId == filter.ClassGradeId)
                .Select(rec => rec.StudentId);
            query = query.Where(r => studentIdsInClass.Contains(r.StudentId));
        }

        return await query.OrderByDescending(r => r.CreatedAtUtc).Take(200).ToListAsync();
    }

    public async Task<FeeDashboardSummary> GetDashboardSummaryAsync()
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ViewFees);

        await using var db = await _contextFactory.CreateDbContextAsync();

        var today = _clock.Today;
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        // SQLite stores decimal as TEXT, and EF Core's SQLite provider can't translate SUM()/AVG() over
        // it server-side — pull the raw amounts back and aggregate client-side instead of using SumAsync.
        var todaysAmounts = await db.FeePaymentLines
            .Where(l => l.Receipt.PaymentDate == today)
            .Select(l => l.AmountPaid)
            .ToListAsync();
        var collectedToday = todaysAmounts.Sum();

        var thisMonthsAmounts = await db.FeePaymentLines
            .Where(l => l.Receipt.PaymentDate >= monthStart && l.Receipt.PaymentDate <= today)
            .Select(l => l.AmountPaid)
            .ToListAsync();
        var collectedThisMonth = thisMonthsAmounts.Sum();

        var outstandingCharges = await db.StudentFeeCharges
            .Where(c => !c.IsWaived && c.AmountPaid < c.AmountDue)
            .Select(c => new { c.StudentId, c.AmountDue, c.AmountPaid })
            .ToListAsync();

        var totalOutstanding = outstandingCharges.Sum(c => c.AmountDue - c.AmountPaid);
        var defaulterCount = outstandingCharges.Select(c => c.StudentId).Distinct().Count();

        return new FeeDashboardSummary(collectedToday, collectedThisMonth, totalOutstanding, defaulterCount);
    }
}
