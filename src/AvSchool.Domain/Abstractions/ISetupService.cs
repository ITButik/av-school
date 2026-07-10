namespace AvSchool.Domain.Abstractions;

public record FreshSetupRequest(
    string SchoolName,
    string? RegistrationNumber,
    string? BoardAffiliation,
    string? PrincipalName,
    string? Phone,
    string? Email,
    string? AddressLine,
    string? City,
    string? State,
    string? PinCode,
    string AdminFullName,
    string AdminUsername,
    string AdminPassword);

public interface ISetupService
{
    /// <summary>True when no school has been configured on this device yet (FR-1).</summary>
    Task<bool> IsFirstRunAsync();

    /// <summary>Creates the school profile, the current academic year (with its durable sequence
    /// counters), default classes/sections/fee categories/hostel block, and the first Admin account —
    /// all in one operation, since none of it is usable in isolation on a brand-new device.</summary>
    Task CompleteFreshSetupAsync(FreshSetupRequest request);
}
