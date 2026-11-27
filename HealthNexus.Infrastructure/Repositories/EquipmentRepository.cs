using HealthNexus.ApplicationLayer.Equipment.Abstractions;
using HealthNexus.Infrastructure.Data;
using EquipmentEntity = HealthNexus.Models.Equipment;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Infrastructure.Repositories;

public sealed class EquipmentRepository : GenericRepository<EquipmentEntity>, IEquipmentRepository
{
    public EquipmentRepository(HealthNexusDbContext context) : base(context)
    {
    }

    public Task<List<EquipmentEntity>> GetAllEquipmentAsync(CancellationToken cancellationToken = default)
    {
        return _context.Equipment.AsNoTracking().ToListAsync(cancellationToken);
    }

    public Task<EquipmentEntity?> GetEquipmentByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Equipment.FirstOrDefaultAsync(equipment => equipment.Id == id, cancellationToken);
    }

    public Task<List<EquipmentEntity>> GetEquipmentByStatusAsync(
        string status,
        CancellationToken cancellationToken = default)
    {
        return _context.Equipment
            .AsNoTracking()
            .Where(equipment => equipment.Status == status)
            .ToListAsync(cancellationToken);
    }

    public Task<List<EquipmentEntity>> GetEquipmentByCategoryAsync(
        string category,
        CancellationToken cancellationToken = default)
    {
        return _context.Equipment
            .AsNoTracking()
            .Where(equipment => equipment.Category == category)
            .ToListAsync(cancellationToken);
    }
}
