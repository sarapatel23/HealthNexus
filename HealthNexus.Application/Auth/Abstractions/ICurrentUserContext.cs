namespace HealthNexus.ApplicationLayer.Auth.Abstractions;

public interface ICurrentUserContext
{
    Task<CurrentUser> GetCurrentUserAsync(CancellationToken cancellationToken = default);
}

public sealed record CurrentUser(int? UserId, string? Role)
{
    public bool IsAdmin => string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase);
    public bool IsDoctor => string.Equals(Role, "Doctor", StringComparison.OrdinalIgnoreCase);
    public bool IsNurse => string.Equals(Role, "Nurse", StringComparison.OrdinalIgnoreCase);
}
