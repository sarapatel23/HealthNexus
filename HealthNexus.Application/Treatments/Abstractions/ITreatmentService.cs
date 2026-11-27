using HealthNexus.ApplicationLayer.Treatments.DTOs;

namespace HealthNexus.ApplicationLayer.Treatments.Abstractions;

public interface ITreatmentService
{
    Task<List<TreatmentDto>> GetAllTreatmentsAsync(CancellationToken cancellationToken = default);
    Task<TreatmentDto?> GetTreatmentByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<TreatmentDto>> GetTreatmentsByPatientAsync(int patientId, CancellationToken cancellationToken = default);
    Task<List<TreatmentDto>> GetTreatmentsByDoctorAsync(int doctorId, CancellationToken cancellationToken = default);
    Task<TreatmentDto> AddTreatmentAsync(TreatmentDto treatment, CancellationToken cancellationToken = default);
    Task<TreatmentDto> UpdateTreatmentAsync(TreatmentDto treatment, CancellationToken cancellationToken = default);
    Task DeleteTreatmentAsync(int id, CancellationToken cancellationToken = default);
}
