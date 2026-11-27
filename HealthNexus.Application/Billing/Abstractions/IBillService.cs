using HealthNexus.ApplicationLayer.Billing.DTOs;

namespace HealthNexus.ApplicationLayer.Billing.Abstractions;

public interface IBillService
{
    Task<List<BillDto>> GetAllBillsAsync(CancellationToken cancellationToken = default);
    Task<BillDto?> GetBillByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<BillDto>> GetBillsByPatientAsync(int patientId, CancellationToken cancellationToken = default);
    Task<BillDto> AddBillAsync(BillDto bill, CancellationToken cancellationToken = default);
    Task<BillDto> UpdateBillAsync(BillDto bill, CancellationToken cancellationToken = default);
    Task DeleteBillAsync(int id, CancellationToken cancellationToken = default);
}
