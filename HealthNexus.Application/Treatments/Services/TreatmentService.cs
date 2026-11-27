using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Treatments.Abstractions;
using HealthNexus.ApplicationLayer.Treatments.DTOs;
using HealthNexus.ApplicationLayer.Treatments.ReadModels;
using HealthNexus.Models;
using HealthNexus.ApplicationLayer.Audit;

namespace HealthNexus.ApplicationLayer.Treatments.Services;

public sealed class TreatmentService : ITreatmentService
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal)
    {
        "Ongoing",
        "Completed",
        "On Hold"
    };

    private readonly ITreatmentRepository _treatmentRepository;
    private readonly IPatientDataStore _patientDataStore;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPatientDataAudit? _patientDataAudit;

    public TreatmentService(
        ITreatmentRepository treatmentRepository,
        IPatientDataStore patientDataStore,
        ICurrentUserContext currentUserContext,
        IPatientDataAudit? patientDataAudit = null)
    {
        _treatmentRepository = treatmentRepository;
        _patientDataStore = patientDataStore;
        _currentUserContext = currentUserContext;
        _patientDataAudit = patientDataAudit;
    }

    public async Task<List<TreatmentDto>> GetAllTreatmentsAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedUserAsync(cancellationToken);
        var records = await _treatmentRepository.GetAllTreatmentsAsync(
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return records.Select(MapToDto).ToList();
    }

    public async Task<TreatmentDto?> GetTreatmentByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedUserAsync(cancellationToken);
        var treatment = await _treatmentRepository.GetTreatmentReadModelByIdAsync(
            id,
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return treatment is null ? null : MapToDto(treatment);
    }

    public async Task<List<TreatmentDto>> GetTreatmentsByPatientAsync(
        int patientId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedUserAsync(cancellationToken);
        var patient = await GetPatientAsync(patientId);
        EnsurePatientAccess(user, patient);
        var records = await _treatmentRepository.GetTreatmentsByPatientAsync(
            patientId,
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return records.Select(MapToDto).ToList();
    }

    public async Task<List<TreatmentDto>> GetTreatmentsByDoctorAsync(
        int doctorId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedUserAsync(cancellationToken);
        var effectiveDoctorId = user.IsAdmin ? doctorId : user.UserId!.Value;
        var records = await _treatmentRepository.GetTreatmentsByDoctorAsync(effectiveDoctorId, cancellationToken);
        return records.Select(MapToDto).ToList();
    }

    public async Task<TreatmentDto> AddTreatmentAsync(
        TreatmentDto treatmentDto,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedUserAsync(cancellationToken);
        ValidateTreatment(treatmentDto);
        var patient = await GetPatientAsync(treatmentDto.PatientId);
        EnsurePatientAccess(user, patient);

        var treatment = new Treatment
        {
            PatientId = patient.Id,
            DoctorId = user.IsDoctor ? user.UserId!.Value : patient.AssignedDoctorId,
            TreatmentName = treatmentDto.TreatmentName.Trim(),
            Description = treatmentDto.Description?.Trim() ?? string.Empty,
            StartDate = treatmentDto.StartDate,
            EndDate = treatmentDto.EndDate,
            Status = treatmentDto.Status,
            TotalCost = treatmentDto.TotalCost,
            PaidAmount = treatmentDto.PaidAmount,
            IsLowCostSupport = treatmentDto.IsLowCostSupport,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _treatmentRepository.AddAsync(treatment);
        _patientDataAudit?.Record("Create", "Treatment", treatment.Id, user.UserId, user.Role, true);
        return MapToDto(await _treatmentRepository.GetTreatmentByIdAsync(treatment.Id, cancellationToken)
            ?? throw new InvalidOperationException("The saved treatment could not be reloaded."));
    }

    public async Task<TreatmentDto> UpdateTreatmentAsync(
        TreatmentDto treatmentDto,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedUserAsync(cancellationToken);
        ValidateTreatment(treatmentDto);
        var treatment = await _treatmentRepository.GetTreatmentForUpdateAsync(treatmentDto.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Treatment {treatmentDto.Id} was not found.");

        var originalPatient = await GetPatientAsync(treatment.PatientId);
        EnsurePatientAccess(user, originalPatient);
        var targetPatient = await GetPatientAsync(treatmentDto.PatientId);
        EnsurePatientAccess(user, targetPatient);
        if (user.IsDoctor && targetPatient.Id != treatment.PatientId)
        {
            throw new UnauthorizedAccessException("Doctors cannot move treatments between patients.");
        }

        treatment.PatientId = targetPatient.Id;
        treatment.DoctorId = user.IsDoctor ? user.UserId!.Value : targetPatient.AssignedDoctorId;
        treatment.TreatmentName = treatmentDto.TreatmentName.Trim();
        treatment.Description = treatmentDto.Description?.Trim() ?? string.Empty;
        treatment.StartDate = treatmentDto.StartDate;
        treatment.EndDate = treatmentDto.EndDate;
        treatment.Status = treatmentDto.Status;
        treatment.TotalCost = treatmentDto.TotalCost;
        treatment.PaidAmount = treatmentDto.PaidAmount;
        treatment.IsLowCostSupport = treatmentDto.IsLowCostSupport;
        treatment.UpdatedAt = DateTime.UtcNow;

        await _treatmentRepository.UpdateAsync(treatment);
        _patientDataAudit?.Record("Update", "Treatment", treatment.Id, user.UserId, user.Role, true);
        return MapToDto(await _treatmentRepository.GetTreatmentByIdAsync(treatment.Id, cancellationToken)
            ?? throw new InvalidOperationException("The updated treatment could not be reloaded."));
    }

    public async Task DeleteTreatmentAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!user.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only administrators can delete treatments.");
        }

        await _treatmentRepository.DeleteAsync(id);
        _patientDataAudit?.Record("Delete", "Treatment", id, user.UserId, user.Role, true);
    }

    private async Task<CurrentUser> GetAuthorizedUserAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (user.IsAdmin || (user.IsDoctor && user.UserId is > 0))
        {
            return user;
        }

        throw new UnauthorizedAccessException("This account cannot access treatments.");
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

    private static void ValidateTreatment(TreatmentDto treatment)
    {
        ArgumentNullException.ThrowIfNull(treatment);
        if (treatment.PatientId <= 0)
        {
            throw new ArgumentException("A valid patient is required.", nameof(treatment.PatientId));
        }

        if (string.IsNullOrWhiteSpace(treatment.TreatmentName) || treatment.TreatmentName.Length > 100)
        {
            throw new ArgumentException("Treatment name is required and cannot exceed 100 characters.", nameof(treatment.TreatmentName));
        }

        if (treatment.Description?.Length > 500)
        {
            throw new ArgumentException("Treatment description cannot exceed 500 characters.", nameof(treatment.Description));
        }

        if (treatment.StartDate == default || treatment.StartDate.Date > DateTime.UtcNow.Date)
        {
            throw new ArgumentException("A valid treatment start date that is not in the future is required.", nameof(treatment.StartDate));
        }

        if (treatment.EndDate.HasValue && treatment.EndDate.Value.Date < treatment.StartDate.Date)
        {
            throw new ArgumentException("Treatment end date cannot be before its start date.", nameof(treatment.EndDate));
        }

        if (!ValidStatuses.Contains(treatment.Status))
        {
            throw new ArgumentException("Status must be Ongoing, Completed, or On Hold.", nameof(treatment.Status));
        }

        if (treatment.TotalCost < 0 || treatment.PaidAmount < 0)
        {
            throw new ArgumentException("Treatment cost and paid amount cannot be negative.");
        }
    }

    private static TreatmentDto MapToDto(TreatmentReadModel treatment)
    {
        return new TreatmentDto
        {
            Id = treatment.Id,
            PatientId = treatment.PatientId,
            PatientName = treatment.PatientName,
            DoctorId = treatment.DoctorId,
            DoctorName = treatment.DoctorName,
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
        };
    }

    private static TreatmentDto MapToDto(Treatment treatment)
    {
        return new TreatmentDto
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
        };
    }
}
