using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class SchoolProfileService : ISchoolProfileService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPermissionService _permissionService;

    public SchoolProfileService(IDbContextFactory<AppDbContext> contextFactory, IPermissionService permissionService)
    {
        _contextFactory = contextFactory;
        _permissionService = permissionService;
    }

    public async Task<SchoolProfile?> GetAsync()
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.SchoolProfiles.FirstOrDefaultAsync();
    }

    public async Task UpdateAsync(
        string name, string? registrationNumber, string? boardAffiliation, string? principalName,
        string? phone, string? email, string? website, string? addressLine, string? city, string? state, string? pinCode)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageSchoolSetup);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var profile = await db.SchoolProfiles.FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("School profile has not been set up yet.");

        profile.Name = name;
        profile.RegistrationNumber = registrationNumber;
        profile.BoardAffiliation = boardAffiliation;
        profile.PrincipalName = principalName;
        profile.Phone = phone;
        profile.Email = email;
        profile.Website = website;
        profile.AddressLine = addressLine;
        profile.City = city;
        profile.State = state;
        profile.PinCode = pinCode;

        await db.SaveChangesAsync();
    }

    public async Task UpdateNotificationPreferencesAsync(bool feeDueReminderEnabled, bool smsAlertsEnabled)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageSchoolSetup);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var profile = await db.SchoolProfiles.FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("School profile has not been set up yet.");

        profile.FeeDueReminderEnabled = feeDueReminderEnabled;
        profile.SmsAlertsEnabled = smsAlertsEnabled;

        await db.SaveChangesAsync();
    }
}
