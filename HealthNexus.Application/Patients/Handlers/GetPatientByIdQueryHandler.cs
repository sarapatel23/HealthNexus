using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Patients.DTOs;
using HealthNexus.ApplicationLayer.Patients.Queries;
using HealthNexus.ApplicationLayer.Audit;

namespace HealthNexus.ApplicationLayer.Patients.Handlers;

public interface IGetPatientByIdQueryHandler
{
    Task<GetPatientByIdResultDto> HandleAsync(
        GetPatientByIdQuery query,
        CancellationToken cancellationToken = default);
}

public sealed class GetPatientByIdQueryHandler : IGetPatientByIdQueryHandler
{
    private readonly IPatientDataStore _patientDataStore;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPatientDataAudit? _patientDataAudit;

    public GetPatientByIdQueryHandler(
        IPatientDataStore patientDataStore,
        ICurrentUserContext currentUserContext,
        IPatientDataAudit? patientDataAudit = null)
    {
        _patientDataStore = patientDataStore;
        _currentUserContext = currentUserContext;
        _patientDataAudit = patientDataAudit;
    }

    public async Task<GetPatientByIdResultDto> HandleAsync(
        GetPatientByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var currentUser = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.IsAdmin && (!currentUser.IsDoctor || currentUser.UserId is not > 0))
        {
            throw new UnauthorizedAccessException("This account cannot access patient records.");
        }

        var patient = await _patientDataStore.GetByIdAsync(query.PatientId, cancellationToken);
        if (patient is not null &&
            !currentUser.IsAdmin &&
            patient.AssignedDoctorId != currentUser.UserId)
        {
            patient = null;
        }

        _patientDataAudit?.Record(
            "Read",
            "Patient",
            query.PatientId,
            currentUser.UserId,
            currentUser.Role,
            patient is not null);

        return new GetPatientByIdResultDto
        {
            Patient = patient == null ? null : PatientResultMapper.Map(patient)
        };
    }
}
