using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AvSchool.Data;

/// <summary>Used only by `dotnet ef migrations add` at design time — the real app supplies its own
/// on-device path via AddAvSchoolData in AvSchool.App's MauiProgram.cs.</summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=design_time.db3")
            .Options;

        return new AppDbContext(options);
    }
}
