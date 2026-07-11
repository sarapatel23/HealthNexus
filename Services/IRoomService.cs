using HealthNexus.DTOs;

namespace HealthNexus.Services
{
    public interface IRoomService
    {
        Task<List<RoomDto>> GetAllRoomsAsync();
        Task<RoomDto> GetRoomByIdAsync(int id);
        Task<List<RoomDto>> GetRoomsByTypeAsync(string roomType);
        Task<List<RoomDto>> GetAvailableRoomsAsync();
        Task<RoomDto> AddRoomAsync(RoomDto roomDto);
        Task<RoomDto> UpdateRoomAsync(RoomDto roomDto);
        Task DeleteRoomAsync(int id);
    }
}
