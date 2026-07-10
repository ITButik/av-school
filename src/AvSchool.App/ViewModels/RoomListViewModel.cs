using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class RoomListViewModel : ViewModelBase
{
    private readonly IRoomService _roomService;

    public ObservableCollection<RoomWithOccupancy> Rooms { get; } = [];
    public ObservableCollection<int> Floors { get; } = [];

    [ObservableProperty] private int? _selectedFloor;

    public RoomListViewModel(IRoomService roomService)
    {
        _roomService = roomService;
        Title = "Rooms";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            var rooms = await _roomService.GetRoomsAsync();
            Floors.Clear();
            foreach (var floor in rooms.Select(r => r.Room.Floor).Distinct().OrderBy(f => f))
                Floors.Add(floor);

            await ApplyFilterAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedFloorChanged(int? value) => _ = ApplyFilterAsync();

    private async Task ApplyFilterAsync()
    {
        var rooms = await _roomService.GetRoomsAsync(SelectedFloor);
        Rooms.Clear();
        foreach (var room in rooms) Rooms.Add(room);
    }

    [RelayCommand]
    private void SetFloorFilter(int? floor) => SelectedFloor = floor;

    [RelayCommand]
    private async Task OpenRoomAsync(RoomWithOccupancy room)
    {
        await Shell.Current.GoToAsync(Routes.RoomEdit, new Dictionary<string, object> { ["roomId"] = room.Room.Id });
    }

    [RelayCommand]
    private async Task AddRoomAsync()
    {
        await Shell.Current.GoToAsync(Routes.RoomEdit, new Dictionary<string, object> { ["roomId"] = 0 });
    }
}
