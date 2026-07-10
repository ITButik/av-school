using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

[QueryProperty(nameof(StudentId), "studentId")]
public partial class HostelAllotmentViewModel : ViewModelBase
{
    private readonly IHostelAllotmentService _hostelAllotmentService;
    private readonly IRoomService _roomService;
    private readonly IStudentService _studentService;

    [ObservableProperty] private int _studentId;
    [ObservableProperty] private Student? _student;
    [ObservableProperty] private HostelAllotment? _currentAllotment;

    public ObservableCollection<RoomWithOccupancy> AvailableRooms { get; } = [];

    [ObservableProperty] private RoomWithOccupancy? _selectedRoom;
    [ObservableProperty] private string _bedNumber = string.Empty;
    [ObservableProperty] private string? _successMessage;

    public HostelAllotmentViewModel(IHostelAllotmentService hostelAllotmentService, IRoomService roomService, IStudentService studentService)
    {
        _hostelAllotmentService = hostelAllotmentService;
        _roomService = roomService;
        _studentService = studentService;
        Title = "Allot Room";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        if (StudentId == 0) return;
        IsBusy = true;
        try
        {
            Student = await _studentService.GetDetailAsync(StudentId);
            CurrentAllotment = await _hostelAllotmentService.GetActiveAllotmentAsync(StudentId);

            var rooms = await _roomService.GetRoomsAsync();
            AvailableRooms.Clear();
            foreach (var room in rooms.Where(r => r.Room.IsActive && r.OccupiedBeds < r.Room.BedCapacity))
                AvailableRooms.Add(room);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task AllotAsync()
    {
        if (IsBusy || SelectedRoom is null) return;
        ErrorMessage = null;
        SuccessMessage = null;

        int? bedNumber = null;
        if (!string.IsNullOrWhiteSpace(BedNumber))
        {
            if (!int.TryParse(BedNumber, out var parsed))
            {
                ErrorMessage = "Bed number must be a number.";
                return;
            }
            bedNumber = parsed;
        }

        IsBusy = true;
        try
        {
            var result = await _hostelAllotmentService.AllotAsync(StudentId, SelectedRoom.Room.Id, bedNumber, confirmTransfer: false, DateOnly.FromDateTime(DateTime.Today));

            if (result.RequiresTransferConfirmation)
            {
                var confirmed = await Shell.Current.DisplayAlert(
                    "Already allotted",
                    $"This student is already allotted to Room {result.ExistingAllotment!.Room.RoomNumber}. Allotting a new room will end that allocation and treat this as a transfer. Continue?",
                    "Transfer", "Cancel");

                if (!confirmed) return;

                result = await _hostelAllotmentService.AllotAsync(StudentId, SelectedRoom.Room.Id, bedNumber, confirmTransfer: true, DateOnly.FromDateTime(DateTime.Today));
            }

            SuccessMessage = $"Allotted to Room {SelectedRoom.Room.RoomNumber}" + (bedNumber is not null ? $", Bed {bedNumber}" : string.Empty) + ".";
            await InitializeAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task VacateAsync()
    {
        if (IsBusy || CurrentAllotment is null) return;

        var confirmed = await Shell.Current.DisplayAlert(
            "Vacate hostel",
            $"End {Student?.FullName}'s allocation to Room {CurrentAllotment.Room.RoomNumber} with no new room assigned. Continue?",
            "Vacate", "Cancel");
        if (!confirmed) return;

        IsBusy = true;
        try
        {
            await _hostelAllotmentService.VacateAsync(StudentId, DateOnly.FromDateTime(DateTime.Today));
            SuccessMessage = "Student vacated.";
            await InitializeAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
