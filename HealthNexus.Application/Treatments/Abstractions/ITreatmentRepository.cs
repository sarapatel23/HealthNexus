using HealthNexus.ApplicationLayer.Abstractions;
using HealthNexus.ApplicationLayer.Treatments.ReadModels;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Treatments.Abstractions;

public interface ITreatmentRepository : IRepository<Treatment>
{
    Task<List<TreatmentReadModel>> GetAllTreatmentsAsync(
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<List<TreatmentReadModel>> GetTreatmentsByPatientAsync(
        int patientId,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<List<TreatmentReadModel>> GetTreatmentsByDoctorAsync(
        int doctorId,
        CancellationToken cancellationToken = default);
    Task<TreatmentReadModel?> GetTreatmentReadModelByIdAsync(
        int id,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<Treatment?> GetTreatmentByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Treatment?> GetTreatmentForUpdateAsync(int id, CancellationToken cancellationToken = default);
}
