using HealthNexus.Infrastructure.Auth;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Infrastructure.Tests;

public class UserAuthenticationStoreTests
{
    [Fact]
    public async Task GetByEmailAsync_IsCaseInsensitiveAndLoadsRole()
    {
        var options = new DbContextOptionsBuilder<HealthNexusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new HealthNexusDbContext(options);
        context.Users.Add(new User
        {
            Id = 1,
            FullName = "Alice Anderson",
            Email = "alice@example.com",
            PasswordHash = "stored-hash",
            RoleId = 2,
            Role = new Role { Id = 2, Name = "Doctor" },
            IsActive = true
        });
        await context.SaveChangesAsync();

        var store = new UserAuthenticationStore(context);

        var user = await store.GetByEmailAsync("ALICE@EXAMPLE.COM");

        Assert.NotNull(user);
        Assert.Equal("Doctor", user.Role!.Name);
    }

    [Fact]
    public async Task UpdateLastLoginAsync_PersistsTheTimestamp()
    {
        var options = new DbContextOptionsBuilder<HealthNexusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new HealthNexusDbContext(options);
        var user = new User
        {
            Id = 1,
            FullName = "Alice Anderson",
            Email = "alice@example.com",
            PasswordHash = "stored-hash",
            RoleId = 2,
            Role = new Role { Id = 2, Name = "Doctor" },
            IsActive = true
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var lastLoginAt = new DateTime(2026, 10, 23, 12, 0, 0, DateTimeKind.Utc);
        var store = new UserAuthenticationStore(context);

        await store.UpdateLastLoginAsync(user, lastLoginAt);

        Assert.Equal(lastLoginAt, await context.Users
            .Where(existingUser => existingUser.Id == user.Id)
            .Select(existingUser => existingUser.LastLoginAt)
            .SingleAsync());
    }
}
