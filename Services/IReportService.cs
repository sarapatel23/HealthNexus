using HealthNexus.DTOs;

namespace HealthNexus.Services
{
    public interface IReportService
    {
        Task<List<ReportDto>> GetAllReportsAsync();
        Task<ReportDto> GetReportByIdAsync(int id);
        Task<List<ReportDto>> GetReportsByPatientAsync(int patientId);
        Task<List<ReportDto>> GetReportsByDoctorAsync(int doctorId);
        Task<List<ReportDto>> GetReportsByTypeAsync(string reportType);
        Task<ReportDto> AddReportAsync(ReportDto reportDto);
        Task<ReportDto> UpdateReportAsync(ReportDto reportDto);
        Task DeleteReportAsync(int id);
    }
}
