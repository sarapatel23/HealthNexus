using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Patients.DTOs;
using HealthNexus.ApplicationLayer.Patients.Queries;

namespace HealthNexus.ApplicationLayer.Patients.Handlers;

public interface IGetActiveDoctorsQueryHandler
{
    Task<IReadOnlyList<ActiveDoctorDto>> HandleAsync(
        GetActiveDoctorsQuery query,
        CancellationToken cancellationToken = default);
}

public sealed class GetActiveDoctorsQueryHandler : IGetActiveDoctorsQueryHandler
{
    private readonly IDoctorLookup _doctorLookup;
    private readonly ICurrentUserContext _currentUserContext;

    public GetActiveDoctorsQueryHandler(
        IDoctorLookup doctorLookup,
        ICurrentUserContext currentUserContext)
    {
        _doctorLookup = doctorLookup;
        _currentUserContext = currentUserContext;
    }

    public async Task<IReadOnlyList<ActiveDoctorDto>> HandleAsync(
        GetActiveDoctorsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var currentUser = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.IsAdmin && !currentUser.IsDoctor)
        {
            throw new UnauthorizedAccessException("This account cannot view active doctors.");
        }

        return await _doctorLookup.GetActiveDoctorsAsync(cancellationToken);
    }
}
