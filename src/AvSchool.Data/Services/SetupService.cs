using AvSchool.Data.Seed;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using AvSchool.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class SetupService : ISetupService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClock _clock;

    public SetupService(IDbContextFactory<AppDbContext> contextFactory, IPasswordHasher passwordHasher, IClock clock)
    {
        _contextFactory = contextFactory;
        _passwordHasher = passwordHasher;
        _clock = clock;
    }

    public async Task<bool> IsFirstRunAsync()
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return !await db.SchoolProfiles.AnyAsync();
    }

    public async Task CompleteFreshSetupAsync(FreshSetupRequest request)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        db.SchoolProfiles.Add(new SchoolProfile
        {
            Name = request.SchoolName,
            RegistrationNumber = request.RegistrationNumber,
            BoardAffiliation = request.BoardAffiliation,
            PrincipalName = request.PrincipalName,
            Phone = request.Phone,
            Email = request.Email,
            AddressLine = request.AddressLine,
            City = request.City,
            State = request.State,
            PinCode = request.PinCode
        });

        var (yearName, start, end) = AcademicYearCalculator.ComputeForDate(_clock.Today);
        var academicYear = new AcademicYear { Name = yearName, StartDate = start, EndDate = end, IsCurrent = true };
        db.AcademicYears.Add(academicYear);
        await db.SaveChangesAsync();

        db.ReceiptSequenceCounters.Add(new ReceiptSequenceCounter { AcademicYearId = academicYear.Id, LastReceiptNumber = 0 });
        db.AdmissionNumberSequenceCounters.Add(new AdmissionNumberSequenceCounter { AcademicYearId = academicYear.Id, LastAdmissionNumber = 0 });

        DefaultDataSeeder.SeedDefaultClassesAndSections(db, academicYear.Id);
        DefaultDataSeeder.SeedDefaultFeeCategories(db);
        DefaultDataSeeder.SeedDefaultHostelBlock(db);
        DefaultDataSeeder.SeedAppMetadata(db);

        db.Users.Add(new User
        {
            FullName = request.AdminFullName,
            Username = request.AdminUsername,
            PasswordHash = _passwordHasher.Hash(request.AdminPassword),
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAtUtc = _clock.UtcNow
        });

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
