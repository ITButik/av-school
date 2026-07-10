using AvSchool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<SchoolProfile> SchoolProfiles => Set<SchoolProfile>();
    public DbSet<AcademicYear> AcademicYears => Set<AcademicYear>();
    public DbSet<ClassGrade> ClassGrades => Set<ClassGrade>();
    public DbSet<Section> Sections => Set<Section>();

    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentAcademicRecord> StudentAcademicRecords => Set<StudentAcademicRecord>();
    public DbSet<StudentFeeAssignment> StudentFeeAssignments => Set<StudentFeeAssignment>();

    public DbSet<FeeCategory> FeeCategories => Set<FeeCategory>();
    public DbSet<FeeStructure> FeeStructures => Set<FeeStructure>();
    public DbSet<StudentFeeCharge> StudentFeeCharges => Set<StudentFeeCharge>();
    public DbSet<FeePaymentLine> FeePaymentLines => Set<FeePaymentLine>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<ReceiptSequenceCounter> ReceiptSequenceCounters => Set<ReceiptSequenceCounter>();
    public DbSet<AdmissionNumberSequenceCounter> AdmissionNumberSequenceCounters => Set<AdmissionNumberSequenceCounter>();

    public DbSet<HostelBlock> HostelBlocks => Set<HostelBlock>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<HostelAllotment> HostelAllotments => Set<HostelAllotment>();

    public DbSet<User> Users => Set<User>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AppMetadata> AppMetadata => Set<AppMetadata>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
