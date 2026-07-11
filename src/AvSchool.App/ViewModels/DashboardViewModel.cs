using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Storage;

namespace AvSchool.App.ViewModels;

public partial class DashboardViewModel : ViewModelBase
{
    private const string PrivacyMaskKey = "dashboard_privacy_mask";

    // Shared with BackupRestoreViewModel — the one authoritative record of "when did this device last
    // export a backup", read here only to decide whether to nudge the user, never written.
    private const string LastExportUtcTicksKey = "backup_last_export_utc_ticks";
    private const int BackupReminderThresholdDays = 7;

    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPermissionService _permissionService;
    private readonly IFeeCollectionService _feeCollectionService;
    private readonly IHostelAllotmentService _hostelAllotmentService;
    private readonly IStudentService _studentService;
    private readonly IAcademicYearService _academicYearService;

    public string WelcomeMessage => _currentUserService.CurrentUser is { } user
        ? $"Welcome, {user.FullName} ({user.Role})"
        : string.Empty;

    [ObservableProperty] private int _studentCount;
    [ObservableProperty] private bool _canViewFees;
    [ObservableProperty] private bool _canViewHostel;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CollectedTodayLabel))]
    [NotifyPropertyChangedFor(nameof(CollectedThisMonthLabel))]
    [NotifyPropertyChangedFor(nameof(TotalOutstandingLabel))]
    private FeeDashboardSummary? _feeSummary;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HostelFeesPendingLabel))]
    private HostelDashboardSummary? _hostelSummary;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CollectedTodayLabel))]
    [NotifyPropertyChangedFor(nameof(CollectedThisMonthLabel))]
    [NotifyPropertyChangedFor(nameof(TotalOutstandingLabel))]
    [NotifyPropertyChangedFor(nameof(HostelFeesPendingLabel))]
    private bool _isPrivacyMasked;

    [ObservableProperty] private string? _backupReminderMessage;

    public string CollectedTodayLabel => IsPrivacyMasked ? "•••••" : $"₹{FeeSummary?.CollectedToday:N0}";
    public string CollectedThisMonthLabel => IsPrivacyMasked ? "•••••" : $"₹{FeeSummary?.CollectedThisMonth:N0}";
    public string TotalOutstandingLabel => IsPrivacyMasked ? "•••••" : $"₹{FeeSummary?.TotalOutstanding:N0}";
    public string HostelFeesPendingLabel => IsPrivacyMasked ? "•••••" : $"₹{HostelSummary?.HostelFeesPending:N0}";

    public ObservableCollection<MoreMenuItem> QuickActions { get; } = [];

    public DashboardViewModel(
        IAuthService authService, ICurrentUserService currentUserService, IPermissionService permissionService,
        IFeeCollectionService feeCollectionService, IHostelAllotmentService hostelAllotmentService,
        IStudentService studentService, IAcademicYearService academicYearService)
    {
        _authService = authService;
        _currentUserService = currentUserService;
        _permissionService = permissionService;
        _feeCollectionService = feeCollectionService;
        _hostelAllotmentService = hostelAllotmentService;
        _studentService = studentService;
        _academicYearService = academicYearService;
        Title = "Home";
        IsPrivacyMasked = Preferences.Default.Get(PrivacyMaskKey, false);
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        var role = _currentUserService.CurrentUser?.Role;
        if (role is null) return;

        IsBusy = true;
        try
        {
            CanViewFees = _permissionService.HasPermission(role.Value, Permission.ViewFees);
            CanViewHostel = _permissionService.HasPermission(role.Value, Permission.ViewHostel);

            var year = await _academicYearService.GetCurrentAsync();
            if (year is not null)
            {
                var students = await _studentService.SearchAsync(year.Id, null, StudentFilter.All);
                StudentCount = students.Count;
            }

            FeeSummary = CanViewFees ? await _feeCollectionService.GetDashboardSummaryAsync() : null;
            HostelSummary = CanViewHostel ? await _hostelAllotmentService.GetDashboardSummaryAsync() : null;

            BuildQuickActions(role.Value);
            RefreshBackupReminder();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void BuildQuickActions(UserRole role)
    {
        QuickActions.Clear();
        if (_permissionService.HasPermission(role, Permission.ManageAdmissions))
            QuickActions.Add(new MoreMenuItem("New Admission", "Admit a new student", true, Routes.Admission));
        if (_permissionService.HasPermission(role, Permission.CollectFees))
            QuickActions.Add(new MoreMenuItem("Collect Fee", "Record a fee payment", true, Routes.FeeCollectionSearch));
        if (_permissionService.HasPermission(role, Permission.AllotHostel))
            QuickActions.Add(new MoreMenuItem("Allot Hostel", "Assign a student to a room", true, Routes.HostelAllotmentSearch));
        if (_permissionService.HasPermission(role, Permission.ViewReports))
            QuickActions.Add(new MoreMenuItem("Reports", "Student, fee & hostel reports", true, Routes.ReportsHome));
    }

    private void RefreshBackupReminder()
    {
        var storedTicks = Preferences.Default.Get(LastExportUtcTicksKey, string.Empty);
        if (!long.TryParse(storedTicks, out var ticks))
        {
            BackupReminderMessage = "You haven't exported a backup yet. Back up your data regularly to avoid losing it.";
            return;
        }

        var daysSinceExport = (DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc)).TotalDays;
        BackupReminderMessage = daysSinceExport >= BackupReminderThresholdDays
            ? $"It's been {(int)daysSinceExport} days since your last backup. Consider exporting one soon."
            : null;
    }

    partial void OnIsPrivacyMaskedChanged(bool value) => Preferences.Default.Set(PrivacyMaskKey, value);

    [RelayCommand]
    private void TogglePrivacyMask() => IsPrivacyMasked = !IsPrivacyMasked;

    [RelayCommand]
    private async Task OpenQuickActionAsync(MoreMenuItem item)
    {
        if (item.Route is not null) await Shell.Current.GoToAsync(item.Route);
    }

    [RelayCommand]
    private async Task OpenBackupAsync() => await Shell.Current.GoToAsync(Routes.BackupRestore);

    [RelayCommand]
    private async Task LogoutAsync()
    {
        _authService.Logout();
        await Shell.Current.GoToAsync($"//{Routes.Login}");
    }
}
