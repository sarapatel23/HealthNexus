using HealthNexus.ApplicationLayer.Appointments.Abstractions;
using HealthNexus.ApplicationLayer.Appointments.DTOs;
using HealthNexus.ApplicationLayer.Appointments.ReadModels;
using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Appointments.Services;

public sealed class AppointmentService : IAppointmentService
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal)
    {
        "Scheduled",
        "Completed",
        "Cancelled",
        "No-show"
    };

    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IPatientDataStore _patientDataStore;
    private readonly ICurrentUserContext _currentUserContext;

    public AppointmentService(
        IAppointmentRepository appointmentRepository,
        IPatientDataStore patientDataStore,
        ICurrentUserContext currentUserContext)
    {
        _appointmentRepository = appointmentRepository;
        _patientDataStore = patientDataStore;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<AppointmentDto>> GetAllAppointmentsAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var appointments = await _appointmentRepository.GetAllAppointmentsAsync(
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return appointments.Select(MapToDto).ToList();
    }

    public async Task<AppointmentDto?> GetAppointmentByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var appointment = await _appointmentRepository.GetAppointmentReadModelByIdAsync(
            id,
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return appointment is null ? null : MapToDto(appointment);
    }

    public async Task<List<AppointmentDto>> GetAppointmentsByPatientAsync(
        int patientId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var patient = await GetPatientAsync(patientId);
        EnsurePatientAccess(user, patient);
        var appointments = await _appointmentRepository.GetAppointmentsByPatientAsync(
            patientId,
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return appointments.Select(MapToDto).ToList();
    }

    public async Task<List<AppointmentDto>> GetAppointmentsByDoctorAsync(
        int doctorId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var effectiveDoctorId = user.IsAdmin ? doctorId : user.UserId!.Value;
        var appointments = await _appointmentRepository.GetAppointmentsByDoctorAsync(
            effectiveDoctorId,
            cancellationToken);
        return appointments.Select(MapToDto).ToList();
    }

    public async Task<List<AppointmentDto>> GetUpcomingAppointmentsAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var appointments = await _appointmentRepository.GetUpcomingAppointmentsAsync(
            DateTime.UtcNow,
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return appointments.Select(MapToDto).ToList();
    }

    public async Task<AppointmentDto> AddAppointmentAsync(
        AppointmentDto appointmentDto,
        CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        ValidateAppointment(appointmentDto);
        var patient = await GetPatientAsync(appointmentDto.PatientId);

        var appointment = new Appointment
        {
            PatientId = patient.Id,
            DoctorId = patient.AssignedDoctorId,
            AppointmentDate = appointmentDto.AppointmentDate,
            Duration = appointmentDto.Duration,
            Status = appointmentDto.Status,
            Reason = appointmentDto.Reason?.Trim() ?? string.Empty,
            Notes = appointmentDto.Notes?.Trim() ?? string.Empty,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        await _appointmentRepository.AddAsync(appointment);
        return MapToDto(await _appointmentRepository.GetAppointmentByIdAsync(appointment.Id, cancellationToken)
            ?? throw new InvalidOperationException("The saved appointment could not be reloaded."));
    }

    public async Task<AppointmentDto> UpdateAppointmentAsync(
        AppointmentDto appointmentDto,
        CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        ValidateAppointment(appointmentDto);
        var appointment = await _appointmentRepository.GetAppointmentByIdAsync(appointmentDto.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Appointment {appointmentDto.Id} was not found.");

        var patient = await GetPatientAsync(appointment.PatientId);
        appointment.DoctorId = patient.AssignedDoctorId;
        appointment.AppointmentDate = appointmentDto.AppointmentDate;
        appointment.Duration = appointmentDto.Duration;
        appointment.Status = appointmentDto.Status;
        appointment.Reason = appointmentDto.Reason?.Trim() ?? string.Empty;
        appointment.Notes = appointmentDto.Notes?.Trim() ?? string.Empty;
        appointment.UpdatedAt = DateTime.UtcNow;

        await _appointmentRepository.UpdateAsync(appointment);
        return MapToDto(await _appointmentRepository.GetAppointmentByIdAsync(appointment.Id, cancellationToken)
            ?? throw new InvalidOperationException("The updated appointment could not be reloaded."));
    }

    public async Task DeleteAppointmentAsync(int id, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        await _appointmentRepository.DeleteAsync(id);
    }

    private async Task<CurrentUser> GetAuthorizedReaderAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (user.IsAdmin || (user.IsDoctor && user.UserId is > 0))
        {
            return user;
        }

        throw new UnauthorizedAccessException("This account cannot access appointments.");
    }

    private async Task RequireAdminAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!user.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only administrators can manage appointments.");
        }
    }

    private async Task<Patient> GetPatientAsync(int patientId)
    {
        if (patientId <= 0)
        {
            throw new ArgumentException("A valid patient is required.", nameof(patientId));
        }

        return await _patientDataStore.GetByIdAsync(patientId)
            ?? throw new KeyNotFoundException($"Patient {patientId} was not found.");
    }

    private static void EnsurePatientAccess(CurrentUser user, Patient patient)
    {
        if (!user.IsAdmin && (!user.IsDoctor || user.UserId != patient.AssignedDoctorId))
        {
            throw new UnauthorizedAccessException("You are not permitted to access this patient's information.");
        }
    }

    private static void ValidateAppointment(AppointmentDto appointment)
    {
        ArgumentNullException.ThrowIfNull(appointment);
        if (appointment.PatientId <= 0)
        {
            throw new ArgumentException("A valid patient is required.", nameof(appointment.PatientId));
        }

        if (appointment.AppointmentDate == default)
        {
            throw new ArgumentException("A valid appointment date is required.", nameof(appointment.AppointmentDate));
        }

        if (appointment.Duration <= TimeSpan.Zero)
        {
            throw new ArgumentException("Appointment duration must be greater than zero.", nameof(appointment.Duration));
        }

        if (!ValidStatuses.Contains(appointment.Status))
        {
            throw new ArgumentException("Status must be Scheduled, Completed, Cancelled, or No-show.", nameof(appointment.Status));
        }

        if (appointment.Reason?.Length > 200)
        {
            throw new ArgumentException("Appointment reason cannot exceed 200 characters.", nameof(appointment.Reason));
        }

        if (appointment.Notes?.Length > 500)
        {
            throw new ArgumentException("Appointment notes cannot exceed 500 characters.", nameof(appointment.Notes));
        }
    }

    private static AppointmentDto MapToDto(AppointmentReadModel appointment)
    {
        return new AppointmentDto
        {
            Id = appointment.Id,
            PatientId = appointment.PatientId,
            PatientName = appointment.PatientName,
            DoctorId = appointment.DoctorId,
            DoctorName = appointment.DoctorName,
            AppointmentDate = appointment.AppointmentDate,
            Duration = appointment.Duration,
            Status = appointment.Status,
            Reason = appointment.Reason,
            Notes = appointment.Notes,
            CreatedAt = appointment.CreatedAt,
            UpdatedAt = appointment.UpdatedAt
        };
    }

    private static AppointmentDto MapToDto(Appointment appointment)
    {
        return new AppointmentDto
        {
            Id = appointment.Id,
            PatientId = appointment.PatientId,
            PatientName = appointment.Patient.FullName,
            DoctorId = appointment.DoctorId,
            DoctorName = appointment.Doctor.FullName,
            AppointmentDate = appointment.AppointmentDate,
            Duration = appointment.Duration,
            Status = appointment.Status,
            Reason = appointment.Reason,
            Notes = appointment.Notes,
            CreatedAt = appointment.CreatedAt,
            UpdatedAt = appointment.UpdatedAt
        };
    }
}
