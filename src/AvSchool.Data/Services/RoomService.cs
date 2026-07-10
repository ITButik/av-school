using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class RoomService : IRoomService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPermissionService _permissionService;

    public RoomService(IDbContextFactory<AppDbContext> contextFactory, IPermissionService permissionService)
    {
        _contextFactory = contextFactory;
        _permissionService = permissionService;
    }

    public async Task<List<RoomWithOccupancy>> GetRoomsAsync(int? floor = null)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();

        var query = db.Rooms.AsQueryable();
        if (floor is not null) query = query.Where(r => r.Floor == floor);

        var rooms = await query.OrderBy(r => r.Floor).ThenBy(r => r.RoomNumber).ToListAsync();
        var occupancyByRoom = await db.HostelAllotments
            .Where(a => a.VacateDate == null)
            .GroupBy(a => a.RoomId)
            .Select(g => new { RoomId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.RoomId, g => g.Count);

        return rooms.Select(r => new RoomWithOccupancy(r, occupancyByRoom.GetValueOrDefault(r.Id))).ToList();
    }

    public async Task<Room> CreateRoomAsync(string roomNumber, int floor, RoomType type, int bedCapacity, string? notes)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageHostel);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var block = await db.HostelBlocks.FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("No hostel block is set up.");

        var room = new Room
        {
            HostelBlockId = block.Id,
            RoomNumber = roomNumber,
            Floor = floor,
            Type = type,
            BedCapacity = bedCapacity,
            Notes = notes,
            IsActive = true
        };
        db.Rooms.Add(room);
        await db.SaveChangesAsync();
        return room;
    }

    public async Task UpdateRoomAsync(int roomId, string roomNumber, int floor, RoomType type, int bedCapacity, string? notes)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageHostel);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var room = await db.Rooms.FindAsync(roomId) ?? throw new InvalidOperationException("Room not found.");

        var currentOccupancy = await db.HostelAllotments.CountAsync(a => a.RoomId == roomId && a.VacateDate == null);
        if (bedCapacity < currentOccupancy)
            throw new InvalidOperationException($"This room currently has {currentOccupancy} occupant(s); capacity can't be set below that.");

        room.RoomNumber = roomNumber;
        room.Floor = floor;
        room.Type = type;
        room.BedCapacity = bedCapacity;
        room.Notes = notes;
        await db.SaveChangesAsync();
    }

    public async Task DeactivateRoomAsync(int roomId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageHostel);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var room = await db.Rooms.FindAsync(roomId) ?? throw new InvalidOperationException("Room not found.");
        room.IsActive = false;
        await db.SaveChangesAsync();
    }

    public async Task ReactivateRoomAsync(int roomId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageHostel);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var room = await db.Rooms.FindAsync(roomId) ?? throw new InvalidOperationException("Room not found.");
        room.IsActive = true;
        await db.SaveChangesAsync();
    }
}
