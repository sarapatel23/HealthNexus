using HealthNexus.Models;
using HealthNexus.DTOs;

namespace HealthNexus.Repositories
{
    public interface IPatientRepository : IRepository<Patient>
    {
        Task<List<PatientDto>> GetPatientsWithDoctorAsync();
    }
}
