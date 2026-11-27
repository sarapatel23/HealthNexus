using HealthNexus.ApplicationLayer.Reports.Abstractions;
using HealthNexus.ApplicationLayer.Reports.ReadModels;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Infrastructure.Repositories;

public sealed class ReportRepository : GenericRepository<Report>, IReportRepository
{
    public ReportRepository(HealthNexusDbContext context) : base(context)
    {
    }

    public Task<List<ReportReadModel>> GetAllReportsAsync(
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Reports.AsNoTracking();
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(report =>
                report.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).ToListAsync(cancellationToken);
    }

    public Task<ReportReadModel?> GetReportReadModelByIdAsync(
        int id,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Reports.AsNoTracking().Where(report => report.Id == id);
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(report =>
                report.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<ReportReadModel>> GetReportsByPatientAsync(
        int patientId,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Reports
            .AsNoTracking()
            .Where(report => report.PatientId == patientId);
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(report =>
                report.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).ToListAsync(cancellationToken);
    }

    public Task<List<ReportReadModel>> GetReportsByDoctorAsync(
        int doctorId,
        CancellationToken cancellationToken = default)
    {
        return ProjectReadModels(_context.Reports
                .AsNoTracking()
                .Where(report => report.Patient.AssignedDoctorId == doctorId))
            .ToListAsync(cancellationToken);
    }

    public Task<List<ReportReadModel>> GetReportsByTypeAsync(
        string reportType,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Reports
            .AsNoTracking()
            .Where(report => report.ReportType == reportType);
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(report =>
                report.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).ToListAsync(cancellationToken);
    }

    public Task<Report?> GetReportByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Reports
            .Include(report => report.Patient)
            .Include(report => report.Doctor)
            .FirstOrDefaultAsync(report => report.Id == id, cancellationToken);
    }

    private static IQueryable<ReportReadModel> ProjectReadModels(IQueryable<Report> query)
    {
        return query.Select(report => new ReportReadModel
        {
            Id = report.Id,
            PatientId = report.PatientId,
            PatientName = report.Patient.FullName,
            DoctorId = report.DoctorId,
            DoctorName = report.Doctor.FullName,
            ReportType = report.ReportType,
            ReportTitle = report.ReportTitle,
            Content = report.Content,
            ReportDate = report.ReportDate,
            Status = report.Status,
            FileUrl = report.FileUrl,
            CreatedAt = report.CreatedAt,
            UpdatedAt = report.UpdatedAt
        });
    }
}
