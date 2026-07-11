using HealthNexus.DTOs;

namespace HealthNexus.Services
{
    public interface IEquipmentService
    {
        Task<List<EquipmentDto>> GetAllEquipmentAsync();
        Task<EquipmentDto> GetEquipmentByIdAsync(int id);
        Task<List<EquipmentDto>> GetEquipmentByStatusAsync(string status);
        Task<List<EquipmentDto>> GetEquipmentByCategoryAsync(string category);
        Task<EquipmentDto> AddEquipmentAsync(EquipmentDto equipmentDto);
        Task<EquipmentDto> UpdateEquipmentAsync(EquipmentDto equipmentDto);
        Task DeleteEquipmentAsync(int id);
    }
}
