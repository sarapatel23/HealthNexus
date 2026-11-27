using HealthNexus.ApplicationLayer.MedicalRecords.DTOs;

namespace HealthNexus.ApplicationLayer.MedicalRecords.Abstractions;

public interface IMedicalRecordService
{
    Task<List<MedicalRecordDto>> GetAllMedicalRecordsAsync(CancellationToken cancellationToken = default);
    Task<List<MedicalRecordDto>> GetRecordsByPatientAsync(int patientId, CancellationToken cancellationToken = default);
    Task<List<MedicalRecordDto>> GetRecordsByDoctorAsync(int doctorId, CancellationToken cancellationToken = default);
    Task<MedicalRecordDto> AddRecordAsync(MedicalRecordDto record, CancellationToken cancellationToken = default);
    Task<MedicalRecordDto> UpdateRecordAsync(MedicalRecordDto record, CancellationToken cancellationToken = default);
    Task DeleteRecordAsync(int id, CancellationToken cancellationToken = default);
}
