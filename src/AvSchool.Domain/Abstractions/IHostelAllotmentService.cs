using AvSchool.Domain.Entities;

namespace AvSchool.Domain.Abstractions;

/// <summary>When the student already has an active allotment and the caller hasn't confirmed a
/// transfer yet, RequiresTransferConfirmation is true and no change is made — the UI shows the
/// existing allotment and asks staff to confirm before proceeding (FR-33).</summary>
public record AllotmentResult(bool RequiresTransferConfirmation, HostelAllotment? ExistingAllotment, HostelAllotment? NewAllotment);

public record HostelDashboardSummary(int TotalRooms, int OccupiedBeds, int VacantBeds, decimal HostelFeesPending);

public interface IHostelAllotmentService
{
    Task<HostelAllotment?> GetActiveAllotmentAsync(int studentId);

    /// <summary>Active allotments, each with Student and Room loaded, optionally narrowed to a floor
    /// and/or specific room (FR-37).</summary>
    Task<List<HostelAllotment>> GetActiveAllotmentsAsync(int? floor = null, int? roomId = null);

    /// <summary>Rejects a full room, an already-occupied bed, or an inactive room (FR-32). If the
    /// student already has an active allotment elsewhere, returns RequiresTransferConfirmation unless
    /// confirmTransfer is true, in which case the old allotment is vacated and the new one created in
    /// the same transaction (FR-33, FR-34).</summary>
    Task<AllotmentResult> AllotAsync(int studentId, int roomId, int? bedNumber, bool confirmTransfer, DateOnly allotmentDate);

    /// <summary>Ends the student's active allotment with no replacement (FR-35).</summary>
    Task VacateAsync(int studentId, DateOnly vacateDate);

    Task<HostelDashboardSummary> GetDashboardSummaryAsync();
}
