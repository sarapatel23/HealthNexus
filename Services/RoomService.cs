using HealthNexus.Data;
using HealthNexus.DTOs;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Services
{
    public class RoomService : IRoomService
    {
        private readonly HealthNexusDbContext _context;

        public RoomService(HealthNexusDbContext context)
        {
            _context = context;
        }

        public async Task<List<RoomDto>> GetAllRoomsAsync()
        {
            var rooms = await _context.Rooms
                .Include(r => r.CurrentPatient)
                .AsNoTracking()
                .ToListAsync();

            return rooms.Select(MapToDto).ToList();
        }

        public async Task<RoomDto> GetRoomByIdAsync(int id)
        {
            var room = await _context.Rooms
                .Include(r => r.CurrentPatient)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);

            return room != null ? MapToDto(room) : null;
        }

        public async Task<List<RoomDto>> GetRoomsByTypeAsync(string roomType)
        {
            var rooms = await _context.Rooms
                .Where(r => r.RoomType == roomType)
                .Include(r => r.CurrentPatient)
                .AsNoTracking()
                .ToListAsync();

            return rooms.Select(MapToDto).ToList();
        }

        public async Task<List<RoomDto>> GetAvailableRoomsAsync()
        {
            var rooms = await _context.Rooms
                .Where(r => r.Status == "Available")
                .Include(r => r.CurrentPatient)
                .AsNoTracking()
                .ToListAsync();

            return rooms.Select(MapToDto).ToList();
        }

        public async Task<RoomDto> AddRoomAsync(RoomDto roomDto)
        {
            var room = new Room
            {
                RoomNumber = roomDto.RoomNumber,
                RoomType = roomDto.RoomType,
                Capacity = roomDto.Capacity,
                CurrentOccupancy = roomDto.CurrentOccupancy,
                Status = roomDto.Status,
                DailyRate = roomDto.DailyRate,
                Facilities = roomDto.Facilities,
                CurrentPatientId = roomDto.CurrentPatientId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();

            room = await _context.Rooms
                .Include(r => r.CurrentPatient)
                .FirstOrDefaultAsync(r => r.Id == room.Id);

            return MapToDto(room);
        }

        public async Task<RoomDto> UpdateRoomAsync(RoomDto roomDto)
        {
            var room = await _context.Rooms.FindAsync(roomDto.Id);
            if (room == null)
                throw new ArgumentException("Room not found");

            room.RoomNumber = roomDto.RoomNumber;
            room.RoomType = roomDto.RoomType;
            room.Capacity = roomDto.Capacity;
            room.CurrentOccupancy = roomDto.CurrentOccupancy;
            room.Status = roomDto.Status;
            room.DailyRate = roomDto.DailyRate;
            room.Facilities = roomDto.Facilities;
            room.CurrentPatientId = roomDto.CurrentPatientId;
            room.UpdatedAt = DateTime.UtcNow;

            _context.Rooms.Update(room);
            await _context.SaveChangesAsync();

            room = await _context.Rooms
                .Include(r => r.CurrentPatient)
                .FirstOrDefaultAsync(r => r.Id == room.Id);

            return MapToDto(room);
        }

        public async Task DeleteRoomAsync(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room != null)
            {
                _context.Rooms.Remove(room);
                await _context.SaveChangesAsync();
            }
        }

        private RoomDto MapToDto(Room room)
        {
            return new RoomDto
            {
                Id = room.Id,
                RoomNumber = room.RoomNumber,
                RoomType = room.RoomType,
                Capacity = room.Capacity,
                CurrentOccupancy = room.CurrentOccupancy,
                Status = room.Status,
                DailyRate = room.DailyRate,
                Facilities = room.Facilities,
                CurrentPatientId = room.CurrentPatientId,
                CurrentPatientName = room.CurrentPatient?.FullName,
                CreatedAt = room.CreatedAt,
                UpdatedAt = room.UpdatedAt
            };
        }
    }
}
