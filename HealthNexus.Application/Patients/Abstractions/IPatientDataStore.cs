using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Patients.Abstractions;

public interface IPatientDataStore
{
    Task<Patient?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Patient> AddAsync(Patient patient, CancellationToken cancellationToken = default);
    Task<Patient> UpdateAsync(Patient patient, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasRelatedRecordsAsync(int patientId, CancellationToken cancellationToken = default);
    Task<(List<Patient> Patients, int TotalCount)> GetPatientsWithDoctorAsync(
        string? searchTerm = null,
        int? assignedDoctorId = null,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);
}
