using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Reports.Abstractions;
using HealthNexus.ApplicationLayer.Reports.DTOs;
using HealthNexus.ApplicationLayer.Reports.ReadModels;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Reports.Services;

public sealed class ReportService : IReportService
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal)
    {
        "Pending",
        "Reviewed",
        "Finalized"
    };

    private readonly IReportRepository _reportRepository;
    private readonly IPatientDataStore _patientDataStore;
    private readonly ICurrentUserContext _currentUserContext;

    public ReportService(
        IReportRepository reportRepository,
        IPatientDataStore patientDataStore,
        ICurrentUserContext currentUserContext)
    {
        _reportRepository = reportRepository;
        _patientDataStore = patientDataStore;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<ReportDto>> GetAllReportsAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var reports = await _reportRepository.GetAllReportsAsync(
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return reports.Select(MapToDto).ToList();
    }

    public async Task<ReportDto?> GetReportByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var report = await _reportRepository.GetReportReadModelByIdAsync(
            id,
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return report is null ? null : MapToDto(report);
    }

    public async Task<List<ReportDto>> GetReportsByPatientAsync(
        int patientId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var patient = await GetPatientAsync(patientId);
        EnsurePatientAccess(user, patient);
        var reports = await _reportRepository.GetReportsByPatientAsync(
            patientId,
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return reports.Select(MapToDto).ToList();
    }

    public async Task<List<ReportDto>> GetReportsByDoctorAsync(
        int doctorId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var effectiveDoctorId = user.IsAdmin ? doctorId : user.UserId!.Value;
        var reports = await _reportRepository.GetReportsByDoctorAsync(effectiveDoctorId, cancellationToken);
        return reports.Select(MapToDto).ToList();
    }

    public async Task<List<ReportDto>> GetReportsByTypeAsync(
        string reportType,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(reportType))
        {
            throw new ArgumentException("Report type is required.", nameof(reportType));
        }

        var reports = await _reportRepository.GetReportsByTypeAsync(
            reportType.Trim(),
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return reports.Select(MapToDto).ToList();
    }

    public async Task<ReportDto> AddReportAsync(
        ReportDto reportDto,
        CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        ValidateReport(reportDto);
        await GetPatientAsync(reportDto.PatientId);

        var report = new Report
        {
            PatientId = reportDto.PatientId,
            DoctorId = reportDto.DoctorId,
            ReportType = reportDto.ReportType.Trim(),
            ReportTitle = reportDto.ReportTitle.Trim(),
            Content = reportDto.Content.Trim(),
            ReportDate = reportDto.ReportDate,
            Status = reportDto.Status,
            FileUrl = reportDto.FileUrl?.Trim() ?? string.Empty,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _reportRepository.AddAsync(report);
        return MapToDto(await _reportRepository.GetReportByIdAsync(report.Id, cancellationToken)
            ?? throw new InvalidOperationException("The saved report could not be reloaded."));
    }

    public async Task<ReportDto> UpdateReportAsync(
        ReportDto reportDto,
        CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        ValidateReport(reportDto);
        var report = await _reportRepository.GetReportByIdAsync(reportDto.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Report {reportDto.Id} was not found.");

        report.ReportType = reportDto.ReportType.Trim();
        report.ReportTitle = reportDto.ReportTitle.Trim();
        report.Content = reportDto.Content.Trim();
        report.ReportDate = reportDto.ReportDate;
        report.Status = reportDto.Status;
        report.FileUrl = reportDto.FileUrl?.Trim() ?? string.Empty;
        report.UpdatedAt = DateTime.UtcNow;

        await _reportRepository.UpdateAsync(report);
        return MapToDto(await _reportRepository.GetReportByIdAsync(report.Id, cancellationToken)
            ?? throw new InvalidOperationException("The updated report could not be reloaded."));
    }

    public async Task DeleteReportAsync(int id, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        await _reportRepository.DeleteAsync(id);
    }

    private async Task<CurrentUser> GetAuthorizedReaderAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (user.IsAdmin || (user.IsDoctor && user.UserId is > 0))
        {
            return user;
        }

        throw new UnauthorizedAccessException("This account cannot access reports.");
    }

    private async Task RequireAdminAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!user.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only administrators can manage reports.");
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
            throw new UnauthorizedAccessException("You are not permitted to access this patient's reports.");
        }
    }

    private static void ValidateReport(ReportDto report)
    {
        ArgumentNullException.ThrowIfNull(report);
        if (report.PatientId <= 0 || report.DoctorId <= 0)
        {
            throw new ArgumentException("A valid patient and doctor are required.");
        }

        if (string.IsNullOrWhiteSpace(report.ReportType) || report.ReportType.Length > 50)
        {
            throw new ArgumentException("Report type is required and cannot exceed 50 characters.", nameof(report.ReportType));
        }

        if (string.IsNullOrWhiteSpace(report.ReportTitle) || report.ReportTitle.Length > 200)
        {
            throw new ArgumentException("Report title is required and cannot exceed 200 characters.", nameof(report.ReportTitle));
        }

        if (string.IsNullOrWhiteSpace(report.Content) || report.Content.Length > 5000)
        {
            throw new ArgumentException("Report content is required and cannot exceed 5000 characters.", nameof(report.Content));
        }

        if (report.ReportDate == default)
        {
            throw new ArgumentException("A valid report date is required.", nameof(report.ReportDate));
        }

        if (!ValidStatuses.Contains(report.Status))
        {
            throw new ArgumentException("Status must be Pending, Reviewed, or Finalized.", nameof(report.Status));
        }

        if (report.FileUrl?.Length > 500)
        {
            throw new ArgumentException("File URL cannot exceed 500 characters.", nameof(report.FileUrl));
        }
    }

    private static ReportDto MapToDto(ReportReadModel report)
    {
        return new ReportDto
        {
            Id = report.Id,
            PatientId = report.PatientId,
            PatientName = report.PatientName,
            DoctorId = report.DoctorId,
            DoctorName = report.DoctorName,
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

    private static ReportDto MapToDto(Report report)
    {
        return new ReportDto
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
        };
    }
}
