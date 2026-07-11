using HealthNexus.Data;
using HealthNexus.DTOs;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Services
{
    public class EquipmentService : IEquipmentService
    {
        private readonly HealthNexusDbContext _context;

        public EquipmentService(HealthNexusDbContext context)
        {
            _context = context;
        }

        public async Task<List<EquipmentDto>> GetAllEquipmentAsync()
        {
            var equipment = await _context.Equipment
                .AsNoTracking()
                .ToListAsync();

            return equipment.Select(MapToDto).ToList();
        }

        public async Task<EquipmentDto> GetEquipmentByIdAsync(int id)
        {
            var equipment = await _context.Equipment
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);

            return equipment != null ? MapToDto(equipment) : null;
        }

        public async Task<List<EquipmentDto>> GetEquipmentByStatusAsync(string status)
        {
            var equipment = await _context.Equipment
                .Where(e => e.Status == status)
                .AsNoTracking()
                .ToListAsync();

            return equipment.Select(MapToDto).ToList();
        }

        public async Task<List<EquipmentDto>> GetEquipmentByCategoryAsync(string category)
        {
            var equipment = await _context.Equipment
                .Where(e => e.Category == category)
                .AsNoTracking()
                .ToListAsync();

            return equipment.Select(MapToDto).ToList();
        }

        public async Task<EquipmentDto> AddEquipmentAsync(EquipmentDto equipmentDto)
        {
            var equipment = new Equipment
            {
                EquipmentName = equipmentDto.EquipmentName,
                EquipmentCode = equipmentDto.EquipmentCode,
                Category = equipmentDto.Category,
                Status = equipmentDto.Status,
                PurchaseDate = equipmentDto.PurchaseDate,
                MaintenanceDate = equipmentDto.MaintenanceDate,
                Location = equipmentDto.Location,
                AvailableQuantity = equipmentDto.AvailableQuantity,
                TotalQuantity = equipmentDto.TotalQuantity,
                ManufacturerName = equipmentDto.ManufacturerName,
                Specifications = equipmentDto.Specifications,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Equipment.Add(equipment);
            await _context.SaveChangesAsync();

            return MapToDto(equipment);
        }

        public async Task<EquipmentDto> UpdateEquipmentAsync(EquipmentDto equipmentDto)
        {
            var equipment = await _context.Equipment.FindAsync(equipmentDto.Id);
            if (equipment == null)
                throw new ArgumentException("Equipment not found");

            equipment.EquipmentName = equipmentDto.EquipmentName;
            equipment.EquipmentCode = equipmentDto.EquipmentCode;
            equipment.Category = equipmentDto.Category;
            equipment.Status = equipmentDto.Status;
            equipment.PurchaseDate = equipmentDto.PurchaseDate;
            equipment.MaintenanceDate = equipmentDto.MaintenanceDate;
            equipment.Location = equipmentDto.Location;
            equipment.AvailableQuantity = equipmentDto.AvailableQuantity;
            equipment.TotalQuantity = equipmentDto.TotalQuantity;
            equipment.ManufacturerName = equipmentDto.ManufacturerName;
            equipment.Specifications = equipmentDto.Specifications;
            equipment.UpdatedAt = DateTime.UtcNow;

            _context.Equipment.Update(equipment);
            await _context.SaveChangesAsync();

            return MapToDto(equipment);
        }

        public async Task DeleteEquipmentAsync(int id)
        {
            var equipment = await _context.Equipment.FindAsync(id);
            if (equipment != null)
            {
                _context.Equipment.Remove(equipment);
                await _context.SaveChangesAsync();
            }
        }

        private EquipmentDto MapToDto(Equipment equipment)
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
}
