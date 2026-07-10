using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Entities;

public class Receipt
{
    public int Id { get; set; }

    public string ReceiptNumber { get; set; } = string.Empty;

    public int AcademicYearId { get; set; }
    public AcademicYear AcademicYear { get; set; } = null!;

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public DateOnly PaymentDate { get; set; }
    public PaymentMode PaymentMode { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? ChequeNumber { get; set; }
    public string? BankName { get; set; }
    public string? Notes { get; set; }

    public int CollectedByUserId { get; set; }
    public User CollectedByUser { get; set; } = null!;

    public decimal TotalAmount { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public List<FeePaymentLine> PaymentLines { get; set; } = [];
}
