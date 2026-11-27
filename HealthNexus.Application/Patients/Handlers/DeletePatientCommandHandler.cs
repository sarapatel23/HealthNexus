using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Commands;
using HealthNexus.ApplicationLayer.Patients.DTOs;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Audit;

namespace HealthNexus.ApplicationLayer.Patients.Handlers;

public interface IDeletePatientCommandHandler
{
    Task<DeletePatientResultDto> HandleAsync(
        DeletePatientCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class DeletePatientCommandHandler : IDeletePatientCommandHandler
{
    private readonly IPatientDataStore _patientDataStore;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPatientDataAudit? _patientDataAudit;

    public DeletePatientCommandHandler(
        IPatientDataStore patientDataStore,
        ICurrentUserContext currentUserContext,
        IPatientDataAudit? patientDataAudit = null)
    {
        _patientDataStore = patientDataStore;
        _currentUserContext = currentUserContext;
        _patientDataAudit = patientDataAudit;
    }

    public async Task<DeletePatientResultDto> HandleAsync(
        DeletePatientCommand command,
        CancellationToken cancellationToken = default)
    {
        var currentUser = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only administrators can delete patient records.");
        }

        PatientCommandValidator.Validate(command);

        var patient = await _patientDataStore.GetByIdAsync(command.PatientId, cancellationToken);
        if (patient == null)
        {
            return new DeletePatientResultDto
            {
                PatientId = command.PatientId,
                Deleted = false
            };
        }

        var hasRelatedRecords = await _patientDataStore.HasRelatedRecordsAsync(
            command.PatientId,
            cancellationToken);
        if (hasRelatedRecords)
        {
            throw new InvalidOperationException("Cannot delete patient because related medical records, treatments, appointments, bills, or reports exist.");
        }

        await _patientDataStore.DeleteAsync(command.PatientId, cancellationToken);
        _patientDataAudit?.Record(
            "Delete",
            "Patient",
            command.PatientId,
            currentUser.UserId,
            currentUser.Role,
            true);

        return new DeletePatientResultDto
        {
            PatientId = command.PatientId,
            Deleted = true
        };
    }
}
