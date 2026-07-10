namespace AvSchool.Domain.Entities;

public class SchoolProfile
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? RegistrationNumber { get; set; }
    public string? BoardAffiliation { get; set; }
    public string? PrincipalName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }
    public string? LogoPath { get; set; }

    public bool FeeDueReminderEnabled { get; set; }
    public bool SmsAlertsEnabled { get; set; }
}
