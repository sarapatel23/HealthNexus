using HealthNexus.ApplicationLayer.Appointments.Abstractions;
using HealthNexus.ApplicationLayer.Appointments.ReadModels;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Infrastructure.Repositories;

public sealed class AppointmentRepository : GenericRepository<Appointment>, IAppointmentRepository
{
    public AppointmentRepository(HealthNexusDbContext context) : base(context)
    {
    }

    public Task<List<AppointmentReadModel>> GetAllAppointmentsAsync(
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Appointments.AsNoTracking();
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(appointment =>
                appointment.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).ToListAsync(cancellationToken);
    }

    public Task<AppointmentReadModel?> GetAppointmentReadModelByIdAsync(
        int id,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Appointments.AsNoTracking().Where(appointment => appointment.Id == id);
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(appointment =>
                appointment.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<AppointmentReadModel>> GetAppointmentsByPatientAsync(
        int patientId,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Where(appointment => appointment.PatientId == patientId);
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(appointment =>
                appointment.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).ToListAsync(cancellationToken);
    }

    public Task<List<AppointmentReadModel>> GetAppointmentsByDoctorAsync(
        int doctorId,
        CancellationToken cancellationToken = default)
    {
        return ProjectReadModels(_context.Appointments
            .AsNoTracking()
            .Where(appointment => appointment.Patient.AssignedDoctorId == doctorId))
            .ToListAsync(cancellationToken);
    }

    public Task<List<AppointmentReadModel>> GetUpcomingAppointmentsAsync(
        DateTime from,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Where(appointment =>
                appointment.AppointmentDate >= from &&
                appointment.Status == "Scheduled");
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(appointment =>
                appointment.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query.OrderBy(appointment => appointment.AppointmentDate))
            .ToListAsync(cancellationToken);
    }

    public Task<Appointment?> GetAppointmentByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Appointments
            .Include(appointment => appointment.Patient)
            .Include(appointment => appointment.Doctor)
            .FirstOrDefaultAsync(appointment => appointment.Id == id, cancellationToken);
    }

    private static IQueryable<AppointmentReadModel> ProjectReadModels(IQueryable<Appointment> query)
    {
        return query.Select(appointment => new AppointmentReadModel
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
        });
    }
}
