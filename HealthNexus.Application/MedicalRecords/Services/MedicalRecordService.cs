using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.MedicalRecords.Abstractions;
using HealthNexus.ApplicationLayer.MedicalRecords.DTOs;
using HealthNexus.ApplicationLayer.MedicalRecords.ReadModels;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.Models;
using HealthNexus.ApplicationLayer.Audit;

namespace HealthNexus.ApplicationLayer.MedicalRecords.Services;

public sealed class MedicalRecordService : IMedicalRecordService
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal)
    {
        "Active",
        "Completed",
        "Archived"
    };

    private readonly IMedicalRecordRepository _medicalRecordRepository;
    private readonly IPatientDataStore _patientDataStore;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPatientDataAudit? _patientDataAudit;

    public MedicalRecordService(
        IMedicalRecordRepository medicalRecordRepository,
        IPatientDataStore patientDataStore,
        ICurrentUserContext currentUserContext,
        IPatientDataAudit? patientDataAudit = null)
    {
        _medicalRecordRepository = medicalRecordRepository;
        _patientDataStore = patientDataStore;
        _currentUserContext = currentUserContext;
        _patientDataAudit = patientDataAudit;
    }

    public async Task<List<MedicalRecordDto>> GetAllMedicalRecordsAsync(CancellationToken cancellationToken = default)
    {
        var currentUser = await GetAuthorizedUserAsync(cancellationToken);
        var doctorScope = currentUser.IsAdmin ? null : currentUser.UserId;
        var records = await _medicalRecordRepository.GetAllMedicalRecordsAsync(doctorScope, cancellationToken);
        return records.Select(MapToDto).ToList();
    }

    public async Task<List<MedicalRecordDto>> GetRecordsByPatientAsync(
        int patientId,
        CancellationToken cancellationToken = default)
    {
        var currentUser = await GetAuthorizedUserAsync(cancellationToken);
        var patient = await GetPatientAsync(patientId);
        EnsurePatientAccess(currentUser, patient);

        var doctorScope = currentUser.IsAdmin ? null : currentUser.UserId;
        var records = await _medicalRecordRepository.GetRecordsByPatientAsync(
            patientId,
            doctorScope,
            cancellationToken);
        return records.Select(MapToDto).ToList();
    }

    public async Task<List<MedicalRecordDto>> GetRecordsByDoctorAsync(
        int doctorId,
        CancellationToken cancellationToken = default)
    {
        var currentUser = await GetAuthorizedUserAsync(cancellationToken);
        var effectiveDoctorId = currentUser.IsAdmin ? doctorId : currentUser.UserId!.Value;
        var records = await _medicalRecordRepository.GetRecordsByDoctorAsync(effectiveDoctorId, cancellationToken);
        return records.Select(MapToDto).ToList();
    }

    public async Task<MedicalRecordDto> AddRecordAsync(
        MedicalRecordDto recordDto,
        CancellationToken cancellationToken = default)
    {
        var currentUser = await GetAuthorizedUserAsync(cancellationToken);
        ValidateRecord(recordDto);
        var patient = await GetPatientAsync(recordDto.PatientId);
        EnsurePatientAccess(currentUser, patient);

        var record = new MedicalRecord
        {
            PatientId = patient.Id,
            DoctorId = currentUser.IsDoctor ? currentUser.UserId!.Value : patient.AssignedDoctorId,
            RecordDate = recordDto.RecordDate,
            Diagnosis = recordDto.Diagnosis.Trim(),
            Treatment = recordDto.Treatment.Trim(),
            Notes = recordDto.Notes.Trim(),
            Status = recordDto.Status,
            CreatedAt = DateTime.UtcNow
        };

        await _medicalRecordRepository.AddAsync(record);
        _patientDataAudit?.Record("Create", "MedicalRecord", record.Id, currentUser.UserId, currentUser.Role, true);
        return MapToDto(await _medicalRecordRepository.GetRecordByIdAsync(record.Id, cancellationToken)
            ?? throw new InvalidOperationException("The saved medical record could not be reloaded."));
    }

    public async Task<MedicalRecordDto> UpdateRecordAsync(
        MedicalRecordDto recordDto,
        CancellationToken cancellationToken = default)
    {
        var currentUser = await GetAuthorizedUserAsync(cancellationToken);
        ValidateRecord(recordDto);
        var record = await _medicalRecordRepository.GetRecordByIdAsync(recordDto.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Medical record {recordDto.Id} was not found.");

        var originalPatient = await GetPatientAsync(record.PatientId);
        EnsurePatientAccess(currentUser, originalPatient);
        var targetPatient = await GetPatientAsync(recordDto.PatientId);
        EnsurePatientAccess(currentUser, targetPatient);

        if (currentUser.IsDoctor && targetPatient.Id != record.PatientId)
        {
            throw new UnauthorizedAccessException("Doctors cannot move medical records between patients.");
        }

        record.PatientId = targetPatient.Id;
        record.DoctorId = currentUser.IsDoctor ? currentUser.UserId!.Value : targetPatient.AssignedDoctorId;
        record.RecordDate = recordDto.RecordDate;
        record.Diagnosis = recordDto.Diagnosis.Trim();
        record.Treatment = recordDto.Treatment.Trim();
        record.Notes = recordDto.Notes.Trim();
        record.Status = recordDto.Status;
        record.UpdatedAt = DateTime.UtcNow;

        await _medicalRecordRepository.UpdateAsync(record);
        _patientDataAudit?.Record("Update", "MedicalRecord", record.Id, currentUser.UserId, currentUser.Role, true);
        return MapToDto(await _medicalRecordRepository.GetRecordByIdAsync(record.Id, cancellationToken)
            ?? throw new InvalidOperationException("The updated medical record could not be reloaded."));
    }

    public async Task DeleteRecordAsync(int id, CancellationToken cancellationToken = default)
    {
        var currentUser = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only administrators can delete medical records.");
        }

        await _medicalRecordRepository.DeleteAsync(id);
        _patientDataAudit?.Record("Delete", "MedicalRecord", id, currentUser.UserId, currentUser.Role, true);
    }

    private async Task<CurrentUser> GetAuthorizedUserAsync(CancellationToken cancellationToken)
    {
        var currentUser = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (currentUser.IsAdmin)
        {
            return currentUser;
        }

        if (currentUser.IsDoctor && currentUser.UserId is > 0)
        {
            return currentUser;
        }

        throw new UnauthorizedAccessException("This account cannot access medical records.");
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

    private static void EnsurePatientAccess(CurrentUser currentUser, Patient patient)
    {
        if (!currentUser.IsAdmin &&
            (!currentUser.IsDoctor || currentUser.UserId != patient.AssignedDoctorId))
        {
            throw new UnauthorizedAccessException("You are not permitted to access this patient's information.");
        }
    }

    private static void ValidateRecord(MedicalRecordDto record)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (record.PatientId <= 0)
        {
            throw new ArgumentException("A valid patient is required.", nameof(record.PatientId));
        }

        if (record.RecordDate == default || record.RecordDate.Date > DateTime.UtcNow.Date)
        {
            throw new ArgumentException("The record date must be a valid date that is not in the future.", nameof(record.RecordDate));
        }

        if (string.IsNullOrWhiteSpace(record.Diagnosis))
        {
            throw new ArgumentException("A diagnosis is required.", nameof(record.Diagnosis));
        }
        if (record.Diagnosis.Length > 2000)
        {
            throw new ArgumentException("Diagnosis cannot exceed 2000 characters.", nameof(record.Diagnosis));
        }

        if (string.IsNullOrWhiteSpace(record.Treatment))
        {
            throw new ArgumentException("Treatment details are required.", nameof(record.Treatment));
        }
        if (record.Treatment.Length > 2000)
        {
            throw new ArgumentException("Treatment cannot exceed 2000 characters.", nameof(record.Treatment));
        }
        if (record.Notes?.Length > 4000)
        {
            throw new ArgumentException("Notes cannot exceed 4000 characters.", nameof(record.Notes));
        }

        if (!ValidStatuses.Contains(record.Status))
        {
            throw new ArgumentException("Status must be Active, Completed, or Archived.", nameof(record.Status));
        }
    }

    private static MedicalRecordDto MapToDto(MedicalRecordReadModel record)
    {
        return new MedicalRecordDto
        {
            Id = record.Id,
            PatientId = record.PatientId,
            PatientName = record.PatientName,
            DoctorId = record.DoctorId,
            DoctorName = record.DoctorName,
            RecordDate = record.RecordDate,
            Diagnosis = record.Diagnosis,
            Treatment = record.Treatment,
            Notes = record.Notes,
            Status = record.Status,
            CreatedAt = record.CreatedAt
        };
    }

    private static MedicalRecordDto MapToDto(MedicalRecord record)
    {
        return new MedicalRecordDto
        {
            Id = record.Id,
            PatientId = record.PatientId,
            PatientName = record.Patient.FullName,
            DoctorId = record.DoctorId,
            DoctorName = record.Doctor.FullName,
            RecordDate = record.RecordDate,
            Diagnosis = record.Diagnosis,
            Treatment = record.Treatment,
            Notes = record.Notes,
            Status = record.Status,
            CreatedAt = record.CreatedAt
        };
    }
}
