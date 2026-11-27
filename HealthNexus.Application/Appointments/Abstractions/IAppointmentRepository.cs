using HealthNexus.ApplicationLayer.Abstractions;
using HealthNexus.ApplicationLayer.Appointments.ReadModels;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Appointments.Abstractions;

public interface IAppointmentRepository : IRepository<Appointment>
{
    Task<List<AppointmentReadModel>> GetAllAppointmentsAsync(
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<AppointmentReadModel?> GetAppointmentReadModelByIdAsync(
        int id,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<List<AppointmentReadModel>> GetAppointmentsByPatientAsync(
        int patientId,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<List<AppointmentReadModel>> GetAppointmentsByDoctorAsync(
        int doctorId,
        CancellationToken cancellationToken = default);
    Task<List<AppointmentReadModel>> GetUpcomingAppointmentsAsync(
        DateTime from,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<Appointment?> GetAppointmentByIdAsync(int id, CancellationToken cancellationToken = default);
}
