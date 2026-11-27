using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Commands;
using HealthNexus.ApplicationLayer.Patients.DTOs;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Audit;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Patients.Handlers;

public interface ICreatePatientCommandHandler
{
    Task<PatientResultDto> HandleAsync(
        CreatePatientCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class CreatePatientCommandHandler : ICreatePatientCommandHandler
{
    private readonly IPatientDataStore _patientDataStore;
    private readonly IDoctorLookup _doctorLookup;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPatientDataAudit? _patientDataAudit;

    public CreatePatientCommandHandler(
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
        CreatePatientCommand command,
        CancellationToken cancellationToken = default)
    {
        var currentUser = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only administrators can create patient records.");
        }

        PatientCommandValidator.Validate(command);

        if (!await _doctorLookup.IsActiveDoctorAsync(command.AssignedDoctorId, cancellationToken))
        {
            throw new InvalidOperationException(
                $"User with id {command.AssignedDoctorId} is not an active doctor.");
        }

        var patient = Patient.Create(
            fullName: command.FullName,
            dateOfBirth: command.DateOfBirth,
            gender: command.Gender,
            contactNumber: command.ContactNumber,
            address: command.Address,
            assignedDoctorId: command.AssignedDoctorId,
            medicalHistory: command.MedicalHistory);

        var savedPatient = await _patientDataStore.AddAsync(patient, cancellationToken);
        _patientDataAudit?.Record(
            "Create",
            "Patient",
            savedPatient.Id,
            currentUser.UserId,
            currentUser.Role,
            true);
        return PatientResultMapper.Map(savedPatient);
    }
}
