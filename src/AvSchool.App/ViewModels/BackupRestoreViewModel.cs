using AvSchool.Domain.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;

namespace AvSchool.App.ViewModels;

public partial class BackupRestoreViewModel : ViewModelBase
{
    private const string LastExportUtcTicksKey = "backup_last_export_utc_ticks";

    private readonly IBackupRestoreService _backupRestoreService;
    private readonly ICurrentUserService _currentUserService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DatabaseSizeLabel))]
    private long _databaseSizeBytes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LastExportLabel))]
    private DateTime? _lastExportUtc;

    [ObservableProperty] private string? _successMessage;

    public string DatabaseSizeLabel => DatabaseSizeBytes >= 1024 * 1024
        ? $"{DatabaseSizeBytes / (1024.0 * 1024.0):N1} MB"
        : $"{DatabaseSizeBytes / 1024.0:N0} KB";

    public string LastExportLabel => LastExportUtc is { } utc
        ? utc.ToLocalTime().ToString("d MMM yyyy, h:mm tt")
        : "Never";

    public BackupRestoreViewModel(IBackupRestoreService backupRestoreService, ICurrentUserService currentUserService)
    {
        _backupRestoreService = backupRestoreService;
        _currentUserService = currentUserService;
        Title = "Backup & Restore";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        ErrorMessage = null;
        SuccessMessage = null;
        IsBusy = true;
        try
        {
            var status = await _backupRestoreService.GetStatusAsync();
            DatabaseSizeBytes = status.DatabaseSizeBytes;

            var storedTicks = Preferences.Default.Get(LastExportUtcTicksKey, string.Empty);
            LastExportUtc = long.TryParse(storedTicks, out var ticks) ? new DateTime(ticks, DateTimeKind.Utc) : null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        if (IsBusy) return;
        ErrorMessage = null;
        SuccessMessage = null;
        IsBusy = true;
        try
        {
            var fileName = $"AvSchool_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.db3";
            var tempPath = Path.Combine(FileSystem.CacheDirectory, fileName);

            await _backupRestoreService.ExportBackupAsync(tempPath);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Save AV School backup",
                File = new ShareFile(tempPath)
            });

            var nowUtc = DateTime.UtcNow;
            Preferences.Default.Set(LastExportUtcTicksKey, nowUtc.Ticks.ToString());
            LastExportUtc = nowUtc;

            var status = await _backupRestoreService.GetStatusAsync();
            DatabaseSizeBytes = status.DatabaseSizeBytes;

            SuccessMessage = "Backup exported. Choose where to save it from the share sheet.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Export failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RestoreAsync()
    {
        if (IsBusy) return;
        ErrorMessage = null;
        SuccessMessage = null;

        var result = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Select a backup file to restore" });
        if (result is null) return;

        var confirmed = await Shell.Current.DisplayAlert(
            "Restore backup",
            "Restoring will replace all current data on this device with the contents of the selected backup. This cannot be undone. Continue?",
            "Restore", "Cancel");
        if (!confirmed) return;

        IsBusy = true;
        try
        {
            var candidatePath = Path.Combine(FileSystem.CacheDirectory, "restore_candidate.db3");
            await using (var source = await result.OpenReadAsync())
            await using (var destination = File.Create(candidatePath))
            {
                await source.CopyToAsync(destination);
            }

            var validation = await _backupRestoreService.ValidateBackupFileAsync(candidatePath);
            if (!validation.IsValid)
            {
                ErrorMessage = validation.ErrorMessage;
                return;
            }

            await _backupRestoreService.RestoreBackupAsync(candidatePath);

            _currentUserService.Clear();
            await Shell.Current.DisplayAlert("Restore complete", "Your data has been restored. Please log in again.", "OK");
            await Shell.Current.GoToAsync($"//{Routes.Login}");
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Restore failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
