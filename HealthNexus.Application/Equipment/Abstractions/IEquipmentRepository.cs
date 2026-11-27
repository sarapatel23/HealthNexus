using HealthNexus.ApplicationLayer.Abstractions;
using EquipmentEntity = HealthNexus.Models.Equipment;

namespace HealthNexus.ApplicationLayer.Equipment.Abstractions;

public interface IEquipmentRepository : IRepository<EquipmentEntity>
{
    Task<List<EquipmentEntity>> GetAllEquipmentAsync(CancellationToken cancellationToken = default);
    Task<EquipmentEntity?> GetEquipmentByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<EquipmentEntity>> GetEquipmentByStatusAsync(string status, CancellationToken cancellationToken = default);
    Task<List<EquipmentEntity>> GetEquipmentByCategoryAsync(string category, CancellationToken cancellationToken = default);
}
