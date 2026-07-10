namespace AvSchool.Domain.Abstractions;

public record BackupValidationResult(bool IsValid, string? ErrorMessage);
public record BackupStatus(long DatabaseSizeBytes);

public interface IBackupRestoreService
{
    /// <summary>WAL-checkpoints the live database, then copies it to destinationFilePath as a single
    /// self-contained file.</summary>
    Task<string> ExportBackupAsync(string destinationFilePath);

    /// <summary>Validates a candidate file without touching the live database.</summary>
    Task<BackupValidationResult> ValidateBackupFileAsync(string candidateFilePath);

    /// <summary>Re-validates, then atomically replaces the live database with the candidate file.
    /// Callers must restart the app process afterward rather than reuse in-memory state.</summary>
    Task RestoreBackupAsync(string validatedCandidateFilePath);

    Task<BackupStatus> GetStatusAsync();
}
