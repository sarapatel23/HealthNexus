using HealthNexus.ApplicationLayer.Rooms.DTOs;

namespace HealthNexus.ApplicationLayer.Rooms.Abstractions;

public interface IRoomService
{
    Task<List<RoomDto>> GetAllRoomsAsync(CancellationToken cancellationToken = default);
    Task<RoomDto?> GetRoomByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<RoomDto>> GetRoomsByTypeAsync(string roomType, CancellationToken cancellationToken = default);
    Task<List<RoomDto>> GetAvailableRoomsAsync(CancellationToken cancellationToken = default);
    Task<RoomDto> AddRoomAsync(RoomDto room, CancellationToken cancellationToken = default);
    Task<RoomDto> UpdateRoomAsync(RoomDto room, CancellationToken cancellationToken = default);
    Task DeleteRoomAsync(int id, CancellationToken cancellationToken = default);
}
