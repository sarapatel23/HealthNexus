using HealthNexus.ApplicationLayer.Treatments.Abstractions;
using HealthNexus.ApplicationLayer.Treatments.ReadModels;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Infrastructure.Repositories;

public sealed class TreatmentRepository : GenericRepository<Treatment>, ITreatmentRepository
{
    public TreatmentRepository(HealthNexusDbContext context) : base(context)
    {
    }

    public Task<List<TreatmentReadModel>> GetAllTreatmentsAsync(
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Treatments.AsNoTracking();
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(treatment => treatment.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).ToListAsync(cancellationToken);
    }

    public Task<List<TreatmentReadModel>> GetTreatmentsByPatientAsync(
        int patientId,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Treatments
            .AsNoTracking()
            .Where(treatment => treatment.PatientId == patientId);
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(treatment => treatment.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).ToListAsync(cancellationToken);
    }

    public Task<List<TreatmentReadModel>> GetTreatmentsByDoctorAsync(
        int doctorId,
        CancellationToken cancellationToken = default)
    {
        return ProjectReadModels(_context.Treatments
            .AsNoTracking()
            .Where(treatment => treatment.Patient.AssignedDoctorId == doctorId))
            .ToListAsync(cancellationToken);
    }

    public Task<TreatmentReadModel?> GetTreatmentReadModelByIdAsync(
        int id,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Treatments.AsNoTracking().Where(treatment => treatment.Id == id);
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(treatment => treatment.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).FirstOrDefaultAsync(cancellationToken);
    }

    public Task<Treatment?> GetTreatmentByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Treatments
            .Include(treatment => treatment.Patient)
            .Include(treatment => treatment.Doctor)
            .FirstOrDefaultAsync(treatment => treatment.Id == id, cancellationToken);
    }

    public Task<Treatment?> GetTreatmentForUpdateAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Treatments.FirstOrDefaultAsync(treatment => treatment.Id == id, cancellationToken);
    }

    private static IQueryable<TreatmentReadModel> ProjectReadModels(IQueryable<Treatment> query)
    {
        return query.Select(treatment => new TreatmentReadModel
        {
            Id = treatment.Id,
            PatientId = treatment.PatientId,
            PatientName = treatment.Patient.FullName,
            DoctorId = treatment.DoctorId,
            DoctorName = treatment.Doctor.FullName,
            TreatmentName = treatment.TreatmentName,
            Description = treatment.Description,
            StartDate = treatment.StartDate,
            EndDate = treatment.EndDate,
            Status = treatment.Status,
            TotalCost = treatment.TotalCost,
            PaidAmount = treatment.PaidAmount,
            IsLowCostSupport = treatment.IsLowCostSupport,
            CreatedAt = treatment.CreatedAt,
            UpdatedAt = treatment.UpdatedAt
        });
    }
}
