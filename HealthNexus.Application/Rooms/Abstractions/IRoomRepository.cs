using HealthNexus.ApplicationLayer.Abstractions;
using HealthNexus.ApplicationLayer.Rooms.ReadModels;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Rooms.Abstractions;

public interface IRoomRepository : IRepository<Room>
{
    Task<List<RoomReadModel>> GetAllRoomsAsync(CancellationToken cancellationToken = default);
    Task<RoomReadModel?> GetRoomReadModelByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<RoomReadModel>> GetRoomsByTypeAsync(string roomType, CancellationToken cancellationToken = default);
    Task<List<RoomReadModel>> GetAvailableRoomsAsync(CancellationToken cancellationToken = default);
    Task<Room?> GetRoomByIdAsync(int id, CancellationToken cancellationToken = default);
}
