using HealthNexus.DTOs;

namespace HealthNexus.Services
{
    public interface IMedicalRecordService
    {
        Task<List<MedicalRecordDto>> GetAllMedicalRecordsAsync();
        Task<List<MedicalRecordDto>> GetRecordsByPatientAsync(int patientId);
        Task<List<MedicalRecordDto>> GetRecordsByDoctorAsync(int doctorId);
        Task<MedicalRecordDto> AddRecordAsync(MedicalRecordDto recordDto);
        Task<MedicalRecordDto> UpdateRecordAsync(MedicalRecordDto recordDto);
        Task DeleteRecordAsync(int id);
    }
}
