using AvSchool.Domain.Entities;

namespace AvSchool.Domain.Abstractions;

public interface ISchoolProfileService
{
    Task<SchoolProfile?> GetAsync();

    Task UpdateAsync(
        string name, string? registrationNumber, string? boardAffiliation, string? principalName,
        string? phone, string? email, string? website, string? addressLine, string? city, string? state, string? pinCode);

    Task UpdateNotificationPreferencesAsync(bool feeDueReminderEnabled, bool smsAlertsEnabled);
}
