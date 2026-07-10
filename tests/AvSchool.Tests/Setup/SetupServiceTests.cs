using AvSchool.Data.Auth;
using AvSchool.Data.Services;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Services;
using AvSchool.Tests.Auth;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Setup;

public class SetupServiceTests
{
    [Fact]
    public async Task IsFirstRun_is_true_before_setup_and_false_after()
    {
        using var testDb = new SqliteTestDatabase();
        var factory = new SingleContextFactory(testDb);
        var service = new SetupService(factory, new BCryptPasswordHasher(), new SystemClock());

        Assert.True(await service.IsFirstRunAsync());

        await service.CompleteFreshSetupAsync(new FreshSetupRequest(
            "Vidya Bharati Public School", "UK/DDN/0472", "CBSE", "Dr. Kavita Rawat",
            "+91 98765 43210", "office@vidyabharati.in", "12 Rajpur Road", "Dehradun", "Uttarakhand", "248001",
            "Dr. Kavita Rawat", "admin", "SecurePass1"));

        Assert.False(await service.IsFirstRunAsync());
    }

    [Fact]
    public async Task Fresh_setup_creates_profile_current_year_with_counters_defaults_and_admin_user()
    {
        using var testDb = new SqliteTestDatabase();
        var factory = new SingleContextFactory(testDb);
        var clock = new SystemClock();
        var hasher = new BCryptPasswordHasher();
        var service = new SetupService(factory, hasher, clock);

        await service.CompleteFreshSetupAsync(new FreshSetupRequest(
            "Vidya Bharati Public School", "UK/DDN/0472", "CBSE", "Dr. Kavita Rawat",
            "+91 98765 43210", "office@vidyabharati.in", "12 Rajpur Road", "Dehradun", "Uttarakhand", "248001",
            "Dr. Kavita Rawat", "admin", "SecurePass1"));

        await using var db = factory.CreateDbContext();

        var profile = Assert.Single(db.SchoolProfiles);
        Assert.Equal("Vidya Bharati Public School", profile.Name);

        var year = Assert.Single(db.AcademicYears);
        Assert.True(year.IsCurrent);

        var receiptCounter = await db.ReceiptSequenceCounters.SingleAsync(c => c.AcademicYearId == year.Id);
        Assert.Equal(0, receiptCounter.LastReceiptNumber);

        var admissionCounter = await db.AdmissionNumberSequenceCounters.SingleAsync(c => c.AcademicYearId == year.Id);
        Assert.Equal(0, admissionCounter.LastAdmissionNumber);

        Assert.True(await db.ClassGrades.AnyAsync(c => c.AcademicYearId == year.Id));
        Assert.True(await db.FeeCategories.AnyAsync());
        Assert.True(await db.HostelBlocks.AnyAsync());
        Assert.True(await db.AppMetadata.AnyAsync(m => m.SchemaMarker == "AvSchool"));

        var admin = await db.Users.SingleAsync(u => u.Username == "admin");
        Assert.Equal(Domain.Enums.UserRole.Admin, admin.Role);
        Assert.True(hasher.Verify("SecurePass1", admin.PasswordHash));
    }
}
