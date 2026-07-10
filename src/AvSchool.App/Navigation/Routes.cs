namespace AvSchool.App;

/// <summary>Centralized Shell route names. Every mutating page registered here must also independently
/// re-check permissions in its ViewModel init — Shell flyout/tab visibility is UX, not the security
/// boundary.</summary>
public static class Routes
{
    public const string Setup = "setup";
    public const string Login = "login";
    public const string Dashboard = "dashboard";
    public const string Students = "students";
    public const string Fees = "fees";
    public const string Hostel = "hostel";
    public const string More = "more";
    public const string SchoolSettings = "schoolsettings";
}
