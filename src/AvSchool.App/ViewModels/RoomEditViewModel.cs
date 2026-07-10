using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

[QueryProperty(nameof(RoomId), "roomId")]
public partial class RoomEditViewModel : ViewModelBase
{
    private readonly IRoomService _roomService;

    public IEnumerable<RoomType> AllRoomTypes => Enum.GetValues<RoomType>();

    [ObservableProperty] private int _roomId;
    [ObservableProperty] private string _roomNumber = string.Empty;
    [ObservableProperty] private string _floor = "1";
    [ObservableProperty] private RoomType _type = RoomType.Double;
    [ObservableProperty] private string _bedCapacity = "2";
    [ObservableProperty] private string _notes = string.Empty;
    [ObservableProperty] private bool _isActive = true;
    [ObservableProperty] private bool _isNewRoom = true;

    public RoomEditViewModel(IRoomService roomService)
    {
        _roomService = roomService;
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        IsNewRoom = RoomId == 0;
        Title = IsNewRoom ? "Add Room" : "Edit Room";
        if (IsNewRoom) return;

        IsBusy = true;
        try
        {
            var rooms = await _roomService.GetRoomsAsync();
            var existing = rooms.FirstOrDefault(r => r.Room.Id == RoomId);
            if (existing is null) return;

            RoomNumber = existing.Room.RoomNumber;
            Floor = existing.Room.Floor.ToString();
            Type = existing.Room.Type;
            BedCapacity = existing.Room.BedCapacity.ToString();
            Notes = existing.Room.Notes ?? string.Empty;
            IsActive = existing.Room.IsActive;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy) return;
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(RoomNumber) || !int.TryParse(Floor, out var floor) || !int.TryParse(BedCapacity, out var capacity) || capacity <= 0)
        {
            ErrorMessage = "Enter a room number, floor, and a valid bed capacity.";
            return;
        }

        IsBusy = true;
        try
        {
            if (IsNewRoom)
                await _roomService.CreateRoomAsync(RoomNumber.Trim(), floor, Type, capacity, string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim());
            else
                await _roomService.UpdateRoomAsync(RoomId, RoomNumber.Trim(), floor, Type, capacity, string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim());

            await Shell.Current.GoToAsync("..");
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
    private async Task ToggleActiveAsync()
    {
        if (IsBusy || IsNewRoom) return;
        IsBusy = true;
        try
        {
            if (IsActive)
                await _roomService.DeactivateRoomAsync(RoomId);
            else
                await _roomService.ReactivateRoomAsync(RoomId);

            IsActive = !IsActive;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
