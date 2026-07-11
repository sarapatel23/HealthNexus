using HealthNexus.Data;
using HealthNexus.DTOs;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Services
{
    public class ReportService : IReportService
    {
        private readonly HealthNexusDbContext _context;

        public ReportService(HealthNexusDbContext context)
        {
            _context = context;
        }

        public async Task<List<ReportDto>> GetAllReportsAsync()
        {
            var reports = await _context.Reports
                .Include(r => r.Patient)
                .Include(r => r.Doctor)
                .AsNoTracking()
                .ToListAsync();

            return reports.Select(MapToDto).ToList();
        }

        public async Task<ReportDto> GetReportByIdAsync(int id)
        {
            var report = await _context.Reports
                .Include(r => r.Patient)
                .Include(r => r.Doctor)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);

            return report != null ? MapToDto(report) : null;
        }

        public async Task<List<ReportDto>> GetReportsByPatientAsync(int patientId)
        {
            var reports = await _context.Reports
                .Where(r => r.PatientId == patientId)
                .Include(r => r.Patient)
                .Include(r => r.Doctor)
                .AsNoTracking()
                .ToListAsync();

            return reports.Select(MapToDto).ToList();
        }

        public async Task<List<ReportDto>> GetReportsByDoctorAsync(int doctorId)
        {
            var reports = await _context.Reports
                .Where(r => r.DoctorId == doctorId)
                .Include(r => r.Patient)
                .Include(r => r.Doctor)
                .AsNoTracking()
                .ToListAsync();

            return reports.Select(MapToDto).ToList();
        }

        public async Task<List<ReportDto>> GetReportsByTypeAsync(string reportType)
        {
            var reports = await _context.Reports
                .Where(r => r.ReportType == reportType)
                .Include(r => r.Patient)
                .Include(r => r.Doctor)
                .AsNoTracking()
                .ToListAsync();

            return reports.Select(MapToDto).ToList();
        }

        public async Task<ReportDto> AddReportAsync(ReportDto reportDto)
        {
            var report = new Report
            {
                PatientId = reportDto.PatientId,
                DoctorId = reportDto.DoctorId,
                ReportType = reportDto.ReportType,
                ReportTitle = reportDto.ReportTitle,
                Content = reportDto.Content,
                ReportDate = reportDto.ReportDate,
                Status = reportDto.Status,
                FileUrl = reportDto.FileUrl,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Reports.Add(report);
            await _context.SaveChangesAsync();

            report = await _context.Reports
                .Include(r => r.Patient)
                .Include(r => r.Doctor)
                .FirstOrDefaultAsync(r => r.Id == report.Id);

            return MapToDto(report);
        }

        public async Task<ReportDto> UpdateReportAsync(ReportDto reportDto)
        {
            var report = await _context.Reports.FindAsync(reportDto.Id);
            if (report == null)
                throw new ArgumentException("Report not found");

            report.ReportType = reportDto.ReportType;
            report.ReportTitle = reportDto.ReportTitle;
            report.Content = reportDto.Content;
            report.ReportDate = reportDto.ReportDate;
            report.Status = reportDto.Status;
            report.FileUrl = reportDto.FileUrl;
            report.UpdatedAt = DateTime.UtcNow;

            _context.Reports.Update(report);
            await _context.SaveChangesAsync();

            report = await _context.Reports
                .Include(r => r.Patient)
                .Include(r => r.Doctor)
                .FirstOrDefaultAsync(r => r.Id == report.Id);

            return MapToDto(report);
        }

        public async Task DeleteReportAsync(int id)
        {
            var report = await _context.Reports.FindAsync(id);
            if (report != null)
            {
                _context.Reports.Remove(report);
                await _context.SaveChangesAsync();
            }
        }

        private ReportDto MapToDto(Report report)
        {
            return new ReportDto
            {
                Id = report.Id,
                PatientId = report.PatientId,
                PatientName = report.Patient?.FullName,
                DoctorId = report.DoctorId,
                DoctorName = report.Doctor?.FullName,
                ReportType = report.ReportType,
                ReportTitle = report.ReportTitle,
                Content = report.Content,
                ReportDate = report.ReportDate,
                Status = report.Status,
                FileUrl = report.FileUrl,
                CreatedAt = report.CreatedAt,
                UpdatedAt = report.UpdatedAt
            };
        }
    }
}
