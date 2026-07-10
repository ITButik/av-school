using AvSchool.Domain.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public enum SetupStep
{
    Chooser,
    FreshForm
}

public partial class SetupViewModel : ViewModelBase
{
    private readonly ISetupService _setupService;
    private readonly IBackupRestoreService _backupRestoreService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChooserStep))]
    [NotifyPropertyChangedFor(nameof(IsFreshFormStep))]
    private SetupStep _step = SetupStep.Chooser;

    public bool IsChooserStep => Step == SetupStep.Chooser;
    public bool IsFreshFormStep => Step == SetupStep.FreshForm;

    // School profile fields
    [ObservableProperty] private string _schoolName = string.Empty;
    [ObservableProperty] private string _registrationNumber = string.Empty;
    [ObservableProperty] private string _boardAffiliation = string.Empty;
    [ObservableProperty] private string _principalName = string.Empty;
    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _addressLine = string.Empty;
    [ObservableProperty] private string _city = string.Empty;
    [ObservableProperty] private string _state = string.Empty;
    [ObservableProperty] private string _pinCode = string.Empty;

    // Admin account fields
    [ObservableProperty] private string _adminFullName = string.Empty;
    [ObservableProperty] private string _adminUsername = string.Empty;
    [ObservableProperty] private string _adminPassword = string.Empty;
    [ObservableProperty] private string _adminConfirmPassword = string.Empty;

    public SetupViewModel(ISetupService setupService, IBackupRestoreService backupRestoreService)
    {
        _setupService = setupService;
        _backupRestoreService = backupRestoreService;
        Title = "Set up AV School";
    }

    [RelayCommand]
    private void ChooseFresh() => Step = SetupStep.FreshForm;

    [RelayCommand]
    private void BackToChooser()
    {
        Step = SetupStep.Chooser;
        ErrorMessage = null;
    }

    [RelayCommand]
    private async Task ChooseImportAsync()
    {
        if (IsBusy) return;
        ErrorMessage = null;

        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Select a backup file" });
            if (result is null) return;

            IsBusy = true;

            var candidatePath = Path.Combine(FileSystem.CacheDirectory, "import_candidate.db3");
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
            await Shell.Current.GoToAsync($"//{Routes.Login}");
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Import failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CompleteFreshSetupAsync()
    {
        if (IsBusy) return;
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(SchoolName))
        {
            ErrorMessage = "School name is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(AdminFullName) || string.IsNullOrWhiteSpace(AdminUsername) || string.IsNullOrWhiteSpace(AdminPassword))
        {
            ErrorMessage = "Fill in the administrator's name, username and password.";
            return;
        }

        if (AdminPassword != AdminConfirmPassword)
        {
            ErrorMessage = "Passwords do not match.";
            return;
        }

        IsBusy = true;
        try
        {
            await _setupService.CompleteFreshSetupAsync(new FreshSetupRequest(
                SchoolName.Trim(),
                NullIfBlank(RegistrationNumber),
                NullIfBlank(BoardAffiliation),
                NullIfBlank(PrincipalName),
                NullIfBlank(Phone),
                NullIfBlank(Email),
                NullIfBlank(AddressLine),
                NullIfBlank(City),
                NullIfBlank(State),
                NullIfBlank(PinCode),
                AdminFullName.Trim(),
                AdminUsername.Trim(),
                AdminPassword));

            await Shell.Current.GoToAsync($"//{Routes.Login}");
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Setup failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string? NullIfBlank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
