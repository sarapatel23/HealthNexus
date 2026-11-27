using HealthNexus.ApplicationLayer.Abstractions;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Patients.Abstractions
{
    public interface IPatientRepository : IRepository<Patient>
    {
        Task<(List<Patient> Patients, int TotalCount)> GetPatientsWithDoctorAsync(
            string? searchTerm = null,
            int? assignedDoctorId = null,
            int pageNumber = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default);
        Task<bool> IsActiveDoctorAsync(int userId, CancellationToken cancellationToken = default);
    }
}
