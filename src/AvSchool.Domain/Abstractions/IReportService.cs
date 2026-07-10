namespace AvSchool.Domain.Abstractions;

public record StudentListReportRow(
    string AdmissionNumber, string FullName, string? Gender, string ClassSectionLabel,
    bool IsHostelResident, string? Phone, string? FatherName, string? FatherPhone, DateOnly AdmissionDate);

public record StudentListReport(List<StudentListReportRow> Rows, int Total, int Hostellers, int DayScholars);

public record FeeCollectionReportRow(
    string ReceiptNumber, DateOnly Date, string StudentName, string ClassSectionLabel,
    string FeeCategoryLabel, decimal Amount, string PaymentMode);

public record FeeCollectionReport(List<FeeCollectionReportRow> Rows, decimal TotalCollected, int PaymentCount);

/// <summary>HostelDue/OtherDue rather than a fixed Tuition/Hostel/Misc split, since fee categories are
/// school-defined (FR-15) — the one dimension the data model consistently distinguishes is
/// FeeCategory.IsHostelSpecific, so that's what separates the two due columns.</summary>
public record PendingFeesReportRow(
    string AdmissionNumber, string StudentName, string ClassSectionLabel, decimal HostelDue, decimal OtherDue)
{
    public decimal TotalDue => HostelDue + OtherDue;
}

public record PendingFeesReport(List<PendingFeesReportRow> Rows, int DefaulterCount, decimal GrandTotalPending);

public record RoomOccupancyReportRow(string RoomNumber, int Floor, int Capacity, int Occupied, int Vacant, List<string> OccupantNames);

public record RoomOccupancyReport(List<RoomOccupancyReportRow> Rows, int TotalCapacity, int TotalOccupied);

public record HostelAllotmentsReportRow(
    string RoomNumber, int? BedNumber, string StudentName, string AdmissionNumber, string ClassSectionLabel, DateOnly AllotmentDate);

public record HostelAllotmentsReport(List<HostelAllotmentsReportRow> Rows, int TotalCount);

public interface IReportService
{
    Task<StudentListReport> GetStudentListReportAsync(int academicYearId, int? classGradeId, int? sectionId);

    Task<FeeCollectionReport> GetFeeCollectionReportAsync(DateOnly fromDate, DateOnly toDate);

    /// <summary>Outstanding as of the given cutoff date — only charges due on or before it count.</summary>
    Task<PendingFeesReport> GetPendingFeesReportAsync(int academicYearId, int? classGradeId, int? sectionId, DateOnly asOfDate);

    Task<RoomOccupancyReport> GetRoomOccupancyReportAsync(int? floor);

    Task<HostelAllotmentsReport> GetHostelAllotmentsReportAsync(int? floor);
}
