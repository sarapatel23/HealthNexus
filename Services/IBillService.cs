using HealthNexus.DTOs;

namespace HealthNexus.Services
{
    public interface IBillService
    {
        Task<List<BillDto>> GetAllBillsAsync();
        Task<BillDto> GetBillByIdAsync(int id);
        Task<List<BillDto>> GetBillsByPatientAsync(int patientId);
        Task<BillDto> AddBillAsync(BillDto billDto);
        Task<BillDto> UpdateBillAsync(BillDto billDto);
        Task DeleteBillAsync(int id);
    }
}
