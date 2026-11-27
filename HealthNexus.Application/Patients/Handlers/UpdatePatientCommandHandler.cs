using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Commands;
using HealthNexus.ApplicationLayer.Patients.DTOs;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Audit;

namespace HealthNexus.ApplicationLayer.Patients.Handlers;

public interface IUpdatePatientCommandHandler
{
    Task<PatientResultDto> HandleAsync(
        UpdatePatientCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class UpdatePatientCommandHandler : IUpdatePatientCommandHandler
{
    private readonly IPatientDataStore _patientDataStore;
    private readonly IDoctorLookup _doctorLookup;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPatientDataAudit? _patientDataAudit;

    public UpdatePatientCommandHandler(
        IPatientDataStore patientDataStore,
        IDoctorLookup doctorLookup,
        ICurrentUserContext currentUserContext,
        IPatientDataAudit? patientDataAudit = null)
    {
        _patientDataStore = patientDataStore;
        _doctorLookup = doctorLookup;
        _currentUserContext = currentUserContext;
        _patientDataAudit = patientDataAudit;
    }

    public async Task<PatientResultDto> HandleAsync(
        UpdatePatientCommand command,
        CancellationToken cancellationToken = default)
    {
        var currentUser = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only administrators can update patient records.");
        }

        PatientCommandValidator.Validate(command);

        var patient = await _patientDataStore.GetByIdAsync(command.Id, cancellationToken);
        if (patient == null)
        {
            throw new KeyNotFoundException($"Patient with id {command.Id} was not found.");
        }

        if (!await _doctorLookup.IsActiveDoctorAsync(command.AssignedDoctorId, cancellationToken))
        {
            throw new InvalidOperationException(
                $"User with id {command.AssignedDoctorId} is not an active doctor.");
        }

        patient.UpdateDetails(
            fullName: command.FullName,
            dateOfBirth: command.DateOfBirth,
            gender: command.Gender,
            contactNumber: command.ContactNumber,
            address: command.Address,
            assignedDoctorId: command.AssignedDoctorId,
            medicalHistory: command.MedicalHistory);

        var savedPatient = await _patientDataStore.UpdateAsync(patient, cancellationToken);
        _patientDataAudit?.Record(
            "Update",
            "Patient",
            savedPatient.Id,
            currentUser.UserId,
            currentUser.Role,
            true);
        return PatientResultMapper.Map(savedPatient);
    }
}
