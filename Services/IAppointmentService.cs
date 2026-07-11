using HealthNexus.DTOs;

namespace HealthNexus.Services
{
    public interface IAppointmentService
    {
        Task<List<AppointmentDto>> GetAllAppointmentsAsync();
        Task<AppointmentDto> GetAppointmentByIdAsync(int id);
        Task<List<AppointmentDto>> GetAppointmentsByPatientAsync(int patientId);
        Task<List<AppointmentDto>> GetAppointmentsByDoctorAsync(int doctorId);
        Task<List<AppointmentDto>> GetUpcomingAppointmentsAsync();
        Task<AppointmentDto> AddAppointmentAsync(AppointmentDto appointmentDto);
        Task<AppointmentDto> UpdateAppointmentAsync(AppointmentDto appointmentDto);
        Task DeleteAppointmentAsync(int id);
    }
}
