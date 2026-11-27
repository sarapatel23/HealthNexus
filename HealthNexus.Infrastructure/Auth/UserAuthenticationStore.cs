using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Infrastructure.Auth;

public sealed class UserAuthenticationStore : IUserAuthenticationStore
{
    private readonly HealthNexusDbContext _dbContext;

    public UserAuthenticationStore(HealthNexusDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<User?> GetByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .Include(user => user.Role)
            .FirstOrDefaultAsync(
                user => user.Email.ToUpper() == normalizedEmail,
                cancellationToken);
    }

    public async Task UpdateLastLoginAsync(
        User user,
        DateTime lastLoginAt,
        CancellationToken cancellationToken = default)
    {
        user.LastLoginAt = lastLoginAt;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
