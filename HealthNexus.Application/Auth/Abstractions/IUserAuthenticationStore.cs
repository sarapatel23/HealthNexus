using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Auth.Abstractions;

public interface IUserAuthenticationStore
{
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task UpdateLastLoginAsync(User user, DateTime lastLoginAt, CancellationToken cancellationToken = default);
}
