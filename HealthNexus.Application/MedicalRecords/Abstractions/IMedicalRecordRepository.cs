using HealthNexus.ApplicationLayer.Abstractions;
using HealthNexus.ApplicationLayer.MedicalRecords.ReadModels;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.MedicalRecords.Abstractions
{
    public interface IMedicalRecordRepository : IRepository<MedicalRecord>
    {
        Task<List<MedicalRecordReadModel>> GetAllMedicalRecordsAsync(
            int? assignedDoctorId,
            CancellationToken cancellationToken = default);
        Task<List<MedicalRecordReadModel>> GetRecordsByPatientAsync(
            int patientId,
            int? assignedDoctorId,
            CancellationToken cancellationToken = default);
        Task<List<MedicalRecordReadModel>> GetRecordsByDoctorAsync(
            int doctorId,
            CancellationToken cancellationToken = default);
        Task<MedicalRecord?> GetRecordByIdAsync(int id, CancellationToken cancellationToken = default);
    }
}
