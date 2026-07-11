using AvSchool.Data;
using AvSchool.Data.BackupRestore;
using AvSchool.Data.Seed;
using AvSchool.Domain.Enums;
using AvSchool.Domain.Services;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Backup;

public class SqliteBackupServiceTests
{
    private static string TempFile() => Path.Combine(Path.GetTempPath(), $"avschool_backup_test_{Guid.NewGuid():N}.db3");

    private static (AppDbContext db, string path) CreateLiveDbWithMetadata()
    {
        var path = TempFile();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path};Pooling=False").Options;
        var db = new AppDbContext(options);
        db.Database.Migrate();
        DefaultDataSeeder.SeedAppMetadata(db);
        db.SaveChanges();
        return (db, path);
    }

    [Fact]
    public async Task Exported_file_validates_as_a_genuine_backup()
    {
        var (liveDb, livePath) = CreateLiveDbWithMetadata();
        await liveDb.DisposeAsync();

        var exportPath = TempFile();
        try
        {
            var factory = new PathBoundContextFactory(livePath);
            var currentUser = new CurrentUserService();
            var service = new SqliteBackupService(new AvSchoolDataPaths { DatabasePath = livePath }, factory, currentUser, new PermissionService(currentUser));

            await service.ExportBackupAsync(exportPath);
            var validation = await service.ValidateBackupFileAsync(exportPath);

            Assert.True(validation.IsValid);
        }
        finally
        {
            CleanUp(livePath);
            CleanUp(exportPath);
        }
    }

    [Fact]
    public async Task Rejects_export_by_a_logged_in_user_without_backup_permission()
    {
        var (liveDb, livePath) = CreateLiveDbWithMetadata();
        await liveDb.DisposeAsync();

        try
        {
            var factory = new PathBoundContextFactory(livePath);
            var currentUser = new CurrentUserService();
            currentUser.SetCurrentUser(TestEntities.User(role: UserRole.Warden));
            var service = new SqliteBackupService(new AvSchoolDataPaths { DatabasePath = livePath }, factory, currentUser, new PermissionService(currentUser));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ExportBackupAsync(TempFile()));
        }
        finally
        {
            CleanUp(livePath);
        }
    }

    [Fact]
    public async Task Allows_export_by_a_logged_in_admin()
    {
        var (liveDb, livePath) = CreateLiveDbWithMetadata();
        await liveDb.DisposeAsync();

        var exportPath = TempFile();
        try
        {
            var factory = new PathBoundContextFactory(livePath);
            var currentUser = new CurrentUserService();
            currentUser.SetCurrentUser(TestEntities.User(role: UserRole.Admin));
            var service = new SqliteBackupService(new AvSchoolDataPaths { DatabasePath = livePath }, factory, currentUser, new PermissionService(currentUser));

            await service.ExportBackupAsync(exportPath);
            var validation = await service.ValidateBackupFileAsync(exportPath);

            Assert.True(validation.IsValid);
        }
        finally
        {
            CleanUp(livePath);
            CleanUp(exportPath);
        }
    }

    [Fact]
    public async Task Rejects_a_corrupt_file_without_touching_the_live_database()
    {
        var (liveDb, livePath) = CreateLiveDbWithMetadata();
        await liveDb.DisposeAsync();

        var corruptPath = TempFile();
        await File.WriteAllTextAsync(corruptPath, "this is not a sqlite database");

        try
        {
            var factory = new PathBoundContextFactory(livePath);
            var currentUser = new CurrentUserService();
            var service = new SqliteBackupService(new AvSchoolDataPaths { DatabasePath = livePath }, factory, currentUser, new PermissionService(currentUser));

            var beforeBytes = await File.ReadAllBytesAsync(livePath);

            var validation = await service.ValidateBackupFileAsync(corruptPath);
            Assert.False(validation.IsValid);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.RestoreBackupAsync(corruptPath));

            var afterBytes = await File.ReadAllBytesAsync(livePath);
            Assert.Equal(beforeBytes, afterBytes);
        }
        finally
        {
            CleanUp(livePath);
            CleanUp(corruptPath);
        }
    }

    [Fact]
    public async Task Restoring_a_valid_backup_replaces_the_live_database()
    {
        var (liveDb, livePath) = CreateLiveDbWithMetadata();
        await liveDb.DisposeAsync();

        // A second, independent "genuine backup" file, distinguishable by its own metadata row content.
        var backupPath = TempFile();
        var backupOptions = new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={backupPath};Pooling=False").Options;
        await using (var backupDb = new AppDbContext(backupOptions))
        {
            backupDb.Database.Migrate();
            DefaultDataSeeder.SeedAppMetadata(backupDb);
            backupDb.SchoolProfiles.Add(new Domain.Entities.SchoolProfile { Name = "Restored School" });
            await backupDb.SaveChangesAsync();
        }

        try
        {
            var factory = new PathBoundContextFactory(livePath);
            var currentUser = new CurrentUserService();
            var service = new SqliteBackupService(new AvSchoolDataPaths { DatabasePath = livePath }, factory, currentUser, new PermissionService(currentUser));

            await service.RestoreBackupAsync(backupPath);

            await using var afterRestore = new AppDbContext(
                new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={livePath};Pooling=False").Options);
            var profile = afterRestore.SchoolProfiles.Single();
            Assert.Equal("Restored School", profile.Name);
        }
        finally
        {
            CleanUp(livePath);
            CleanUp(backupPath);
            CleanUp(livePath + ".bak");
        }
    }

    private static void CleanUp(string path)
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        foreach (var candidate in new[] { path, path + "-wal", path + "-shm" })
        {
            TryDeleteWithRetry(candidate);
        }
    }

    private static void TryDeleteWithRetry(string path)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
                return;
            }
            catch (IOException) when (attempt < 4)
            {
                Thread.Sleep(50);
            }
        }
    }

    private sealed class PathBoundContextFactory : IDbContextFactory<AppDbContext>
    {
        private readonly string _path;
        public PathBoundContextFactory(string path) => _path = path;

        public AppDbContext CreateDbContext() =>
            new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={_path};Pooling=False").Options);
    }
}
