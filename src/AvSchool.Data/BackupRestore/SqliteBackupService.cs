using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.BackupRestore;

public class SqliteBackupService : IBackupRestoreService
{
    private readonly string _dbPath;
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPermissionService _permissionService;

    public SqliteBackupService(
        AvSchoolDataPaths paths, IDbContextFactory<AppDbContext> contextFactory,
        ICurrentUserService currentUserService, IPermissionService permissionService)
    {
        _dbPath = paths.DatabasePath;
        _contextFactory = contextFactory;
        _currentUserService = currentUserService;
        _permissionService = permissionService;
    }

    /// <summary>No permission check while first-run setup is choosing "import existing data" (no user is
    /// logged in yet); once a session exists, only Admin may export/restore.</summary>
    private void EnsurePermissionIfLoggedIn()
    {
        if (_currentUserService.CurrentUser is not null)
            _permissionService.EnsureCurrentUserHasPermission(Permission.ManageBackupRestore);
    }

    public async Task<string> ExportBackupAsync(string destinationFilePath)
    {
        EnsurePermissionIfLoggedIn();
        await CheckpointAsync();
        File.Copy(_dbPath, destinationFilePath, overwrite: true);
        return destinationFilePath;
    }

    public async Task<BackupValidationResult> ValidateBackupFileAsync(string candidateFilePath)
    {
        if (!File.Exists(candidateFilePath))
            return new BackupValidationResult(false, "That file could not be found.");

        try
        {
            await using var connection = new SqliteConnection($"Data Source={candidateFilePath};Mode=ReadOnly");
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT SchemaMarker FROM AppMetadata LIMIT 1";
            var result = await command.ExecuteScalarAsync();

            return result is string marker && marker == "AvSchool"
                ? new BackupValidationResult(true, null)
                : new BackupValidationResult(false, "This file doesn't look like an AV School backup.");
        }
        catch (Exception)
        {
            return new BackupValidationResult(false, "This file is not a valid or readable backup.");
        }
    }

    public async Task RestoreBackupAsync(string validatedCandidateFilePath)
    {
        EnsurePermissionIfLoggedIn();

        var validation = await ValidateBackupFileAsync(validatedCandidateFilePath);
        if (!validation.IsValid)
            throw new InvalidOperationException(validation.ErrorMessage ?? "Invalid backup file.");

        SqliteConnection.ClearAllPools();

        if (File.Exists(_dbPath))
            File.Copy(_dbPath, _dbPath + ".bak", overwrite: true);

        File.Copy(validatedCandidateFilePath, _dbPath, overwrite: true);

        foreach (var suffix in new[] { "-wal", "-shm" })
        {
            var sidecar = _dbPath + suffix;
            if (File.Exists(sidecar)) File.Delete(sidecar);
        }
    }

    public Task<BackupStatus> GetStatusAsync()
    {
        var size = File.Exists(_dbPath) ? new FileInfo(_dbPath).Length : 0;
        return Task.FromResult(new BackupStatus(size));
    }

    private async Task CheckpointAsync()
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        await db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE);");
    }
}
