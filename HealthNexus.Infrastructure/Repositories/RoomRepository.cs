using HealthNexus.ApplicationLayer.Rooms.Abstractions;
using HealthNexus.ApplicationLayer.Rooms.ReadModels;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Infrastructure.Repositories;

public sealed class RoomRepository : GenericRepository<Room>, IRoomRepository
{
    public RoomRepository(HealthNexusDbContext context) : base(context)
    {
    }

    public Task<List<RoomReadModel>> GetAllRoomsAsync(CancellationToken cancellationToken = default)
    {
        return ProjectReadModels(_context.Rooms.AsNoTracking()).ToListAsync(cancellationToken);
    }

    public Task<RoomReadModel?> GetRoomReadModelByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return ProjectReadModels(_context.Rooms.AsNoTracking().Where(room => room.Id == id))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<RoomReadModel>> GetRoomsByTypeAsync(
        string roomType,
        CancellationToken cancellationToken = default)
    {
        return ProjectReadModels(_context.Rooms
            .AsNoTracking()
            .Where(room => room.RoomType == roomType))
            .ToListAsync(cancellationToken);
    }

    public Task<List<RoomReadModel>> GetAvailableRoomsAsync(CancellationToken cancellationToken = default)
    {
        return ProjectReadModels(_context.Rooms
            .AsNoTracking()
            .Where(room => room.Status == "Available"))
            .ToListAsync(cancellationToken);
    }

    public Task<Room?> GetRoomByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Rooms
            .Include(room => room.CurrentPatient)
            .FirstOrDefaultAsync(room => room.Id == id, cancellationToken);
    }

    private static IQueryable<RoomReadModel> ProjectReadModels(IQueryable<Room> query)
    {
        return query.Select(room => new RoomReadModel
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
            CurrentPatientName = room.CurrentPatient == null ? null : room.CurrentPatient.FullName,
            CreatedAt = room.CreatedAt,
            UpdatedAt = room.UpdatedAt
        });
    }
}
