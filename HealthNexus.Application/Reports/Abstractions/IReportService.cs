using HealthNexus.ApplicationLayer.Reports.DTOs;

namespace HealthNexus.ApplicationLayer.Reports.Abstractions;

public interface IReportService
{
    Task<List<ReportDto>> GetAllReportsAsync(CancellationToken cancellationToken = default);
    Task<ReportDto?> GetReportByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<ReportDto>> GetReportsByPatientAsync(int patientId, CancellationToken cancellationToken = default);
    Task<List<ReportDto>> GetReportsByDoctorAsync(int doctorId, CancellationToken cancellationToken = default);
    Task<List<ReportDto>> GetReportsByTypeAsync(string reportType, CancellationToken cancellationToken = default);
    Task<ReportDto> AddReportAsync(ReportDto report, CancellationToken cancellationToken = default);
    Task<ReportDto> UpdateReportAsync(ReportDto report, CancellationToken cancellationToken = default);
    Task DeleteReportAsync(int id, CancellationToken cancellationToken = default);
}
