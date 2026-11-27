using HealthNexus.ApplicationLayer.Appointments.DTOs;

namespace HealthNexus.ApplicationLayer.Appointments.Abstractions;

public interface IAppointmentService
{
    Task<List<AppointmentDto>> GetAllAppointmentsAsync(CancellationToken cancellationToken = default);
    Task<AppointmentDto?> GetAppointmentByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<AppointmentDto>> GetAppointmentsByPatientAsync(int patientId, CancellationToken cancellationToken = default);
    Task<List<AppointmentDto>> GetAppointmentsByDoctorAsync(int doctorId, CancellationToken cancellationToken = default);
    Task<List<AppointmentDto>> GetUpcomingAppointmentsAsync(CancellationToken cancellationToken = default);
    Task<AppointmentDto> AddAppointmentAsync(AppointmentDto appointment, CancellationToken cancellationToken = default);
    Task<AppointmentDto> UpdateAppointmentAsync(AppointmentDto appointment, CancellationToken cancellationToken = default);
    Task DeleteAppointmentAsync(int id, CancellationToken cancellationToken = default);
}
