using HealthNexus.ApplicationLayer.Abstractions;
using HealthNexus.ApplicationLayer.Reports.ReadModels;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Reports.Abstractions;

public interface IReportRepository : IRepository<Report>
{
    Task<List<ReportReadModel>> GetAllReportsAsync(
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<ReportReadModel?> GetReportReadModelByIdAsync(
        int id,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<List<ReportReadModel>> GetReportsByPatientAsync(
        int patientId,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<List<ReportReadModel>> GetReportsByDoctorAsync(
        int doctorId,
        CancellationToken cancellationToken = default);
    Task<List<ReportReadModel>> GetReportsByTypeAsync(
        string reportType,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default);
    Task<Report?> GetReportByIdAsync(int id, CancellationToken cancellationToken = default);
}
