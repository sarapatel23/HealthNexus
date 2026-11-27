using HealthNexus.ApplicationLayer.Equipment.DTOs;

namespace HealthNexus.ApplicationLayer.Equipment.Abstractions;

public interface IEquipmentService
{
    Task<List<EquipmentDto>> GetAllEquipmentAsync(CancellationToken cancellationToken = default);
    Task<EquipmentDto?> GetEquipmentByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<EquipmentDto>> GetEquipmentByStatusAsync(string status, CancellationToken cancellationToken = default);
    Task<List<EquipmentDto>> GetEquipmentByCategoryAsync(string category, CancellationToken cancellationToken = default);
    Task<EquipmentDto> AddEquipmentAsync(EquipmentDto equipment, CancellationToken cancellationToken = default);
    Task<EquipmentDto> UpdateEquipmentAsync(EquipmentDto equipment, CancellationToken cancellationToken = default);
    Task DeleteEquipmentAsync(int id, CancellationToken cancellationToken = default);
}
