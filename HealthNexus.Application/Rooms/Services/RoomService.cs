using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Rooms.Abstractions;
using HealthNexus.ApplicationLayer.Rooms.DTOs;
using HealthNexus.ApplicationLayer.Rooms.ReadModels;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Rooms.Services;

public sealed class RoomService : IRoomService
{
    private static readonly HashSet<string> ValidRoomTypes = new(StringComparer.Ordinal)
    {
        "ICU",
        "Private",
        "Semi-Private",
        "General",
        "General Ward"
    };

    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal)
    {
        "Available",
        "Occupied",
        "Maintenance"
    };

    private readonly IRoomRepository _roomRepository;
    private readonly IPatientDataStore _patientDataStore;
    private readonly ICurrentUserContext _currentUserContext;

    public RoomService(
        IRoomRepository roomRepository,
        IPatientDataStore patientDataStore,
        ICurrentUserContext currentUserContext)
    {
        _roomRepository = roomRepository;
        _patientDataStore = patientDataStore;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<RoomDto>> GetAllRoomsAsync(CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        return (await _roomRepository.GetAllRoomsAsync(cancellationToken)).Select(MapToDto).ToList();
    }

    public async Task<RoomDto?> GetRoomByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        var room = await _roomRepository.GetRoomReadModelByIdAsync(id, cancellationToken);
        return room is null ? null : MapToDto(room);
    }

    public async Task<List<RoomDto>> GetRoomsByTypeAsync(
        string roomType,
        CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(roomType))
        {
            throw new ArgumentException("Room type is required.", nameof(roomType));
        }

        return (await _roomRepository.GetRoomsByTypeAsync(roomType.Trim(), cancellationToken))
            .Select(MapToDto)
            .ToList();
    }

    public async Task<List<RoomDto>> GetAvailableRoomsAsync(CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        return (await _roomRepository.GetAvailableRoomsAsync(cancellationToken)).Select(MapToDto).ToList();
    }

    public async Task<RoomDto> AddRoomAsync(RoomDto roomDto, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        ValidateRoom(roomDto);
        await EnsurePatientExistsAsync(roomDto.CurrentPatientId);

        var room = new Room
        {
            RoomNumber = roomDto.RoomNumber.Trim(),
            RoomType = roomDto.RoomType.Trim(),
            Capacity = roomDto.Capacity,
            CurrentOccupancy = roomDto.CurrentOccupancy,
            Status = roomDto.Status,
            DailyRate = roomDto.DailyRate,
            Facilities = roomDto.Facilities?.Trim() ?? string.Empty,
            CurrentPatientId = roomDto.CurrentPatientId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        await _roomRepository.AddAsync(room);
        return MapToDto(await _roomRepository.GetRoomByIdAsync(room.Id, cancellationToken)
            ?? throw new InvalidOperationException("The saved room could not be reloaded."));
    }

    public async Task<RoomDto> UpdateRoomAsync(RoomDto roomDto, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        ValidateRoom(roomDto);
        await EnsurePatientExistsAsync(roomDto.CurrentPatientId);
        var room = await _roomRepository.GetRoomByIdAsync(roomDto.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Room {roomDto.Id} was not found.");

        room.RoomNumber = roomDto.RoomNumber.Trim();
        room.RoomType = roomDto.RoomType.Trim();
        room.Capacity = roomDto.Capacity;
        room.CurrentOccupancy = roomDto.CurrentOccupancy;
        room.Status = roomDto.Status;
        room.DailyRate = roomDto.DailyRate;
        room.Facilities = roomDto.Facilities?.Trim() ?? string.Empty;
        room.CurrentPatientId = roomDto.CurrentPatientId;
        room.UpdatedAt = DateTime.UtcNow;

        await _roomRepository.UpdateAsync(room);
        return MapToDto(await _roomRepository.GetRoomByIdAsync(room.Id, cancellationToken)
            ?? throw new InvalidOperationException("The updated room could not be reloaded."));
    }

    public async Task DeleteRoomAsync(int id, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        await _roomRepository.DeleteAsync(id);
    }

    private async Task RequireAdminAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!user.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only administrators can access room management.");
        }
    }

    private async Task EnsurePatientExistsAsync(int? patientId)
    {
        if (patientId.HasValue && await _patientDataStore.GetByIdAsync(patientId.Value) is null)
        {
            throw new KeyNotFoundException($"Patient {patientId.Value} was not found.");
        }
    }

    private static void ValidateRoom(RoomDto room)
    {
        ArgumentNullException.ThrowIfNull(room);
        if (string.IsNullOrWhiteSpace(room.RoomNumber) || room.RoomNumber.Length > 20)
        {
            throw new ArgumentException("Room number is required and cannot exceed 20 characters.", nameof(room.RoomNumber));
        }

        if (!ValidRoomTypes.Contains(room.RoomType))
        {
            throw new ArgumentException("Room type is not supported.", nameof(room.RoomType));
        }

        if (room.Capacity is < 1 or > 100 ||
            room.CurrentOccupancy < 0 ||
            room.CurrentOccupancy > room.Capacity)
        {
            throw new ArgumentException("Room occupancy must be between zero and the room capacity.");
        }

        if (!ValidStatuses.Contains(room.Status))
        {
            throw new ArgumentException("Room status is not supported.", nameof(room.Status));
        }

        if (room.DailyRate < 0)
        {
            throw new ArgumentException("Daily rate cannot be negative.", nameof(room.DailyRate));
        }

        if (room.Facilities?.Length > 500)
        {
            throw new ArgumentException("Facilities cannot exceed 500 characters.", nameof(room.Facilities));
        }
    }

    private static RoomDto MapToDto(RoomReadModel room)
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
            CurrentPatientName = room.CurrentPatientName,
            CreatedAt = room.CreatedAt,
            UpdatedAt = room.UpdatedAt
        };
    }

    private static RoomDto MapToDto(Room room)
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
