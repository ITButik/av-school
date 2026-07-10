using AvSchool.Data;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Tests.TestSupport;

/// <summary>Real file-based SQLite database per test — not EF's InMemory provider, which silently
/// ignores the filtered unique indexes this schema's correctness depends on.</summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly string _dbPath;

    public SqliteTestDatabase()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"avschool_test_{Guid.NewGuid():N}.db3");
    }

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_dbPath};Pooling=False")
            .Options;

        var db = new AppDbContext(options);
        db.Database.Migrate();
        return db;
    }

    public void Dispose()
    {
        DeleteIfExists(_dbPath);
        DeleteIfExists(_dbPath + "-wal");
        DeleteIfExists(_dbPath + "-shm");
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }
}
