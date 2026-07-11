using HealthNexus.DTOs;

namespace HealthNexus.Services
{
    public interface IPatientService
    {
        Task<List<PatientDto>> GetAllPatientsAsync();
        Task<PatientDto> GetPatientByIdAsync(int id);
        Task<PatientDto> AddPatientAsync(PatientDto patientDto);
        Task<PatientDto> UpdatePatientAsync(PatientDto patientDto);
        Task DeletePatientAsync(int id);
    }
}
