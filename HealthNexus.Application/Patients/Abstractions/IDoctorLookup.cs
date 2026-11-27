namespace HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Patients.DTOs;

public interface IDoctorLookup
{
    Task<bool> IsActiveDoctorAsync(int userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ActiveDoctorDto>> GetActiveDoctorsAsync(
        CancellationToken cancellationToken = default);
}
