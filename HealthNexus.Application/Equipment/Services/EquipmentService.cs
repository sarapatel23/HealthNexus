using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Equipment.Abstractions;
using HealthNexus.ApplicationLayer.Equipment.DTOs;
using EquipmentEntity = HealthNexus.Models.Equipment;

namespace HealthNexus.ApplicationLayer.Equipment.Services;

public sealed class EquipmentService : IEquipmentService
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal)
    {
        "Available",
        "In Use",
        "Maintenance",
        "Inactive"
    };

    private readonly IEquipmentRepository _equipmentRepository;
    private readonly ICurrentUserContext _currentUserContext;

    public EquipmentService(
        IEquipmentRepository equipmentRepository,
        ICurrentUserContext currentUserContext)
    {
        _equipmentRepository = equipmentRepository;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<EquipmentDto>> GetAllEquipmentAsync(CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        return (await _equipmentRepository.GetAllEquipmentAsync(cancellationToken))
            .Select(MapToDto)
            .ToList();
    }

    public async Task<EquipmentDto?> GetEquipmentByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        var equipment = await _equipmentRepository.GetEquipmentByIdAsync(id, cancellationToken);
        return equipment is null ? null : MapToDto(equipment);
    }

    public async Task<List<EquipmentDto>> GetEquipmentByStatusAsync(
        string status,
        CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        if (!ValidStatuses.Contains(status))
        {
            throw new ArgumentException("Equipment status is not supported.", nameof(status));
        }

        return (await _equipmentRepository.GetEquipmentByStatusAsync(status, cancellationToken))
            .Select(MapToDto)
            .ToList();
    }

    public async Task<List<EquipmentDto>> GetEquipmentByCategoryAsync(
        string category,
        CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(category))
        {
            throw new ArgumentException("Equipment category is required.", nameof(category));
        }

        return (await _equipmentRepository.GetEquipmentByCategoryAsync(category.Trim(), cancellationToken))
            .Select(MapToDto)
            .ToList();
    }

    public async Task<EquipmentDto> AddEquipmentAsync(
        EquipmentDto equipmentDto,
        CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        ValidateEquipment(equipmentDto);
        var equipment = new EquipmentEntity
        {
            EquipmentName = equipmentDto.EquipmentName.Trim(),
            EquipmentCode = equipmentDto.EquipmentCode.Trim(),
            Category = equipmentDto.Category.Trim(),
            Status = equipmentDto.Status,
            PurchaseDate = equipmentDto.PurchaseDate,
            MaintenanceDate = equipmentDto.MaintenanceDate,
            Location = equipmentDto.Location?.Trim() ?? string.Empty,
            AvailableQuantity = equipmentDto.AvailableQuantity,
            TotalQuantity = equipmentDto.TotalQuantity,
            ManufacturerName = equipmentDto.ManufacturerName?.Trim() ?? string.Empty,
            Specifications = equipmentDto.Specifications?.Trim() ?? string.Empty,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var savedEquipment = await _equipmentRepository.AddAsync(equipment);
        return MapToDto(savedEquipment);
    }

    public async Task<EquipmentDto> UpdateEquipmentAsync(
        EquipmentDto equipmentDto,
        CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        ValidateEquipment(equipmentDto);
        var equipment = await _equipmentRepository.GetEquipmentByIdAsync(equipmentDto.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Equipment {equipmentDto.Id} was not found.");

        equipment.EquipmentName = equipmentDto.EquipmentName.Trim();
        equipment.EquipmentCode = equipmentDto.EquipmentCode.Trim();
        equipment.Category = equipmentDto.Category.Trim();
        equipment.Status = equipmentDto.Status;
        equipment.PurchaseDate = equipmentDto.PurchaseDate;
        equipment.MaintenanceDate = equipmentDto.MaintenanceDate;
        equipment.Location = equipmentDto.Location?.Trim() ?? string.Empty;
        equipment.AvailableQuantity = equipmentDto.AvailableQuantity;
        equipment.TotalQuantity = equipmentDto.TotalQuantity;
        equipment.ManufacturerName = equipmentDto.ManufacturerName?.Trim() ?? string.Empty;
        equipment.Specifications = equipmentDto.Specifications?.Trim() ?? string.Empty;
        equipment.UpdatedAt = DateTime.UtcNow;

        return MapToDto(await _equipmentRepository.UpdateAsync(equipment));
    }

    public async Task DeleteEquipmentAsync(int id, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        await _equipmentRepository.DeleteAsync(id);
    }

    private async Task RequireAdminAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!user.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only administrators can access equipment management.");
        }
    }

    private static void ValidateEquipment(EquipmentDto equipment)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        if (string.IsNullOrWhiteSpace(equipment.EquipmentName) || equipment.EquipmentName.Length > 100)
        {
            throw new ArgumentException("Equipment name is required and cannot exceed 100 characters.", nameof(equipment.EquipmentName));
        }

        if (string.IsNullOrWhiteSpace(equipment.EquipmentCode) || equipment.EquipmentCode.Length > 50)
        {
            throw new ArgumentException("Equipment code is required and cannot exceed 50 characters.", nameof(equipment.EquipmentCode));
        }

        if (string.IsNullOrWhiteSpace(equipment.Category) || equipment.Category.Length > 50)
        {
            throw new ArgumentException("Equipment category is required and cannot exceed 50 characters.", nameof(equipment.Category));
        }

        if (!ValidStatuses.Contains(equipment.Status))
        {
            throw new ArgumentException("Equipment status is not supported.", nameof(equipment.Status));
        }

        if (equipment.PurchaseDate == default)
        {
            throw new ArgumentException("A valid purchase date is required.", nameof(equipment.PurchaseDate));
        }

        if (equipment.MaintenanceDate.HasValue &&
            equipment.MaintenanceDate.Value.Date < equipment.PurchaseDate.Date)
        {
            throw new ArgumentException("Maintenance date cannot be before purchase date.", nameof(equipment.MaintenanceDate));
        }

        if (equipment.AvailableQuantity < 0 ||
            equipment.TotalQuantity is < 1 or > 1000 ||
            equipment.AvailableQuantity > equipment.TotalQuantity)
        {
            throw new ArgumentException("Available quantity must be between zero and total quantity.");
        }

    }

    private static EquipmentDto MapToDto(EquipmentEntity equipment)
    {
        return new EquipmentDto
        {
            Id = equipment.Id,
            EquipmentName = equipment.EquipmentName,
            EquipmentCode = equipment.EquipmentCode,
            Category = equipment.Category,
            Status = equipment.Status,
            PurchaseDate = equipment.PurchaseDate,
            MaintenanceDate = equipment.MaintenanceDate,
            Location = equipment.Location,
            AvailableQuantity = equipment.AvailableQuantity,
            TotalQuantity = equipment.TotalQuantity,
            ManufacturerName = equipment.ManufacturerName,
            Specifications = equipment.Specifications,
            CreatedAt = equipment.CreatedAt,
            UpdatedAt = equipment.UpdatedAt
        };
    }
}
