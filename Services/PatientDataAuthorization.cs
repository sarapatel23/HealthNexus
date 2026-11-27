using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Services;

public sealed class PatientDataAuthorization
{
    private readonly ICurrentUserContext _currentUserContext;
    private readonly HealthNexusDbContext _dbContext;

    public PatientDataAuthorization(
        ICurrentUserContext currentUserContext,
        HealthNexusDbContext dbContext)
    {
        _currentUserContext = currentUserContext;
        _dbContext = dbContext;
    }

    public Task<CurrentUser> GetCurrentUserAsync()
    {
        return _currentUserContext.GetCurrentUserAsync();
    }

    public async Task RequirePatientReadAsync(int patientId)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser.IsAdmin)
        {
            return;
        }

        if (currentUser.IsDoctor &&
            currentUser.UserId is > 0 &&
            await _dbContext.Patients.AnyAsync(patient =>
                patient.Id == patientId &&
                patient.AssignedDoctorId == currentUser.UserId.Value))
        {
            return;
        }

        throw new UnauthorizedAccessException("You are not permitted to access this patient's information.");
    }

    public async Task RequireCareWriteAsync(int patientId)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser.IsAdmin)
        {
            return;
        }

        if (currentUser.IsDoctor &&
            currentUser.UserId is > 0 &&
            await _dbContext.Patients.AnyAsync(patient =>
                patient.Id == patientId &&
                patient.AssignedDoctorId == currentUser.UserId.Value))
        {
            return;
        }

        throw new UnauthorizedAccessException("You are not permitted to modify care for this patient.");
    }

    public async Task RequireAdminAsync()
    {
        var currentUser = await GetCurrentUserAsync();
        if (!currentUser.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only administrators can perform this operation.");
        }
    }

    public async Task<int?> GetDoctorScopeAsync()
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser.IsAdmin)
        {
            return null;
        }

        if (currentUser.IsDoctor && currentUser.UserId is > 0)
        {
            return currentUser.UserId.Value;
        }

        throw new UnauthorizedAccessException("This account cannot access patient information.");
    }
}
