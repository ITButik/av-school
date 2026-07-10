using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Abstractions;

public record FeePaymentLineRequest(int StudentFeeChargeId, decimal Amount);

public record FeePaymentRequest(
    int StudentId,
    PaymentMode PaymentMode,
    string? ReferenceNumber,
    string? ChequeNumber,
    string? BankName,
    string? Notes,
    DateOnly PaymentDate,
    List<FeePaymentLineRequest> Lines);

public record FeeDashboardSummary(decimal CollectedToday, decimal CollectedThisMonth, decimal TotalOutstanding, int DefaulterCount);

public record ReceiptFilter(
    string? SearchText,
    int? FeeCategoryId,
    int? ClassGradeId,
    DateOnly? FromDate,
    DateOnly? ToDate);

public interface IFeeCollectionService
{
    /// <summary>Lazily materializes any monthly/one-time charges the student owes up to today (FR-19),
    /// then returns every non-waived charge with a remaining balance, each with FeeCategory loaded.</summary>
    Task<List<StudentFeeCharge>> GetOutstandingChargesAsync(int studentId);

    /// <summary>An ad-hoc charge not tied to a fee category (FR-20's "custom/other fee description").</summary>
    Task<StudentFeeCharge> AddCustomChargeAsync(int studentId, string description, decimal amount, DateOnly dueDate);

    /// <summary>Records one or more line payments against existing charges in a single receipt (FR-20).
    /// Each line's amount may be less than that charge's remaining balance — a genuine partial payment
    /// (FR-21) — and is capped at the remaining balance to prevent overpayment. The receipt number is
    /// drawn from the academic year's durable sequence counter in the same transaction (FR-24).</summary>
    Task<Receipt> RecordPaymentAsync(FeePaymentRequest request);

    /// <summary>Full receipt detail for viewing or re-sharing (FR-25), with line items, student, and the
    /// collecting staff member loaded.</summary>
    Task<Receipt?> GetReceiptAsync(int receiptId);

    Task<List<Receipt>> GetRecentReceiptsAsync(int take = 20);

    /// <summary>Recent transactions filtered by any combination of student name/admission number, fee
    /// category, class, and payment date range (FR-27's list, with filters).</summary>
    Task<List<Receipt>> SearchReceiptsAsync(ReceiptFilter filter);

    Task<FeeDashboardSummary> GetDashboardSummaryAsync();
}
