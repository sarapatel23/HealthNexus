using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.DTOs;
using HealthNexus.ApplicationLayer.Patients.Queries;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Audit;

namespace HealthNexus.ApplicationLayer.Patients.Handlers;

public interface IGetPatientsQueryHandler
{
    Task<GetPatientsResultDto> HandleAsync(
        GetPatientsQuery query,
        CancellationToken cancellationToken = default);
}

public sealed class GetPatientsQueryHandler : IGetPatientsQueryHandler
{
    private readonly IPatientDataStore _patientDataStore;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPatientDataAudit? _patientDataAudit;

    public GetPatientsQueryHandler(
        IPatientDataStore patientDataStore,
        ICurrentUserContext currentUserContext,
        IPatientDataAudit? patientDataAudit = null)
    {
        _patientDataStore = patientDataStore;
        _currentUserContext = currentUserContext;
        _patientDataAudit = patientDataAudit;
    }

    public async Task<GetPatientsResultDto> HandleAsync(
        GetPatientsQuery query,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(query.PageNumber, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var currentUser = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        int? assignedDoctorId = null;
        if (currentUser.IsDoctor && currentUser.UserId is > 0)
        {
            assignedDoctorId = currentUser.UserId;
        }
        else if (!currentUser.IsAdmin)
        {
            throw new UnauthorizedAccessException("This account cannot access patient records.");
        }

        var page = await _patientDataStore.GetPatientsWithDoctorAsync(
            query.SearchTerm,
            currentUser.IsAdmin ? query.AssignedDoctorId : assignedDoctorId,
            pageNumber,
            pageSize,
            cancellationToken);

        _patientDataAudit?.Record(
            "List",
            "Patient",
            null,
            currentUser.UserId,
            currentUser.Role,
            true);

        return new GetPatientsResultDto
        {
            Patients = page.Patients
                .Select(PatientResultMapper.Map)
                .ToList(),
            TotalCount = page.TotalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }
}
