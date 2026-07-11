using HealthNexus.Models;
using HealthNexus.DTOs;

namespace HealthNexus.Repositories
{
    public interface IMedicalRecordRepository : IRepository<MedicalRecord>
    {
        Task<List<MedicalRecordDto>> GetRecordsByPatientAsync(int patientId);
        Task<List<MedicalRecordDto>> GetRecordsByDoctorAsync(int doctorId);
    }
}
