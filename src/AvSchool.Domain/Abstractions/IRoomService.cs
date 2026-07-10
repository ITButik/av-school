using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Abstractions;

public record RoomWithOccupancy(Room Room, int OccupiedBeds);

public interface IRoomService
{
    Task<List<RoomWithOccupancy>> GetRoomsAsync(int? floor = null);
    Task<Room> CreateRoomAsync(string roomNumber, int floor, RoomType type, int bedCapacity, string? notes);
    Task UpdateRoomAsync(int roomId, string roomNumber, int floor, RoomType type, int bedCapacity, string? notes);
    Task DeactivateRoomAsync(int roomId);
    Task ReactivateRoomAsync(int roomId);
}
