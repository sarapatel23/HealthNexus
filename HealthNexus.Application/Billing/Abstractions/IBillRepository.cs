using HealthNexus.ApplicationLayer.Abstractions;
using HealthNexus.ApplicationLayer.Billing.ReadModels;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Billing.Abstractions;

public interface IBillRepository : IRepository<Bill>
{
    Task<List<BillReadModel>> GetAllBillsAsync(
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<BillReadModel?> GetBillReadModelByIdAsync(
        int id,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<List<BillReadModel>> GetBillsByPatientAsync(
        int patientId,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<Bill?> GetBillByIdAsync(int id, CancellationToken cancellationToken = default);
}
