using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Auth.Commands;
using HealthNexus.ApplicationLayer.Auth.Handlers;
using HealthNexus.Models;
using Xunit;

namespace HealthNexus.Domain.Tests;

public class AuthCommandHandlerTests
{
    [Fact]
    public async Task Login_WithValidCredentials_NormalizesEmailAndReturnsUserRole()
    {
        var user = new User
        {
            Id = 12,
            FullName = "Dr. Alice Anderson",
            Email = "alice@example.com",
            PasswordHash = "stored-hash",
            IsActive = true,
            Role = new Role { Name = "Doctor" }
        };
        var store = new FakeUserAuthenticationStore(user);
        var handler = new LoginCommandHandler(store, new FakePasswordHashService());

        var result = await handler.HandleAsync(
            new LoginCommand("  ALICE@EXAMPLE.COM ", "correct-password"));

        Assert.True(result.Succeeded);
        Assert.Equal(12, result.UserId);
        Assert.Equal("Dr. Alice Anderson", result.FullName);
        Assert.Equal("Doctor", result.Role);
        Assert.Equal("ALICE@EXAMPLE.COM", store.LastNormalizedEmail);
        Assert.NotNull(store.LastLoginAt);
        Assert.Equal(store.LastLoginAt, user.LastLoginAt);
    }

    [Fact]
    public async Task Login_WithInactiveUser_ReturnsGenericFailureWithoutUpdatingLastLogin()
    {
        var user = new User
        {
            Id = 12,
            Email = "alice@example.com",
            PasswordHash = "stored-hash",
            IsActive = false,
            Role = new Role { Name = "Doctor" }
        };
        var store = new FakeUserAuthenticationStore(user);
        var handler = new LoginCommandHandler(store, new FakePasswordHashService());

        var result = await handler.HandleAsync(
            new LoginCommand("alice@example.com", "correct-password"));

        Assert.False(result.Succeeded);
        Assert.Equal("Invalid email or password.", result.Message);
        Assert.Null(result.UserId);
        Assert.Null(store.LastLoginAt);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsGenericFailure()
    {
        var user = new User
        {
            Id = 12,
            Email = "alice@example.com",
            PasswordHash = "stored-hash",
            IsActive = true,
            Role = new Role { Name = "Doctor" }
        };
        var store = new FakeUserAuthenticationStore(user);
        var handler = new LoginCommandHandler(
            store,
            new FakePasswordHashService { PasswordIsValid = false });

        var result = await handler.HandleAsync(
            new LoginCommand("alice@example.com", "wrong-password"));

        Assert.False(result.Succeeded);
        Assert.Equal("Invalid email or password.", result.Message);
        Assert.Null(store.LastLoginAt);
    }

    [Fact]
    public async Task Login_WithEmptyInput_DoesNotQueryTheUserStore()
    {
        var store = new FakeUserAuthenticationStore();
        var handler = new LoginCommandHandler(store, new FakePasswordHashService());

        var result = await handler.HandleAsync(new LoginCommand(" ", ""));

        Assert.False(result.Succeeded);
        Assert.Null(store.LastNormalizedEmail);
    }

    [Fact]
    public async Task Login_PropagatesCancellationTokenToAuthenticationStore()
    {
        var user = new User
        {
            Id = 12,
            FullName = "Dr. Alice Anderson",
            Email = "alice@example.com",
            PasswordHash = "stored-hash",
            IsActive = true,
            Role = new Role { Name = "Doctor" }
        };
        var store = new FakeUserAuthenticationStore(user);
        var cancellationToken = new CancellationTokenSource().Token;
        var handler = new LoginCommandHandler(store, new FakePasswordHashService());

        var result = await handler.HandleAsync(
            new LoginCommand("alice@example.com", "correct-password"),
            cancellationToken);

        Assert.True(result.Succeeded);
        Assert.Equal(cancellationToken, store.LastGetCancellationToken);
        Assert.Equal(cancellationToken, store.LastUpdateCancellationToken);
    }

    private sealed class FakePasswordHashService : IPasswordHashService
    {
        public bool PasswordIsValid { get; init; } = true;

        public string HashPassword(string password) => $"hash:{password}";

        public bool VerifyPassword(string password, string passwordHash) => PasswordIsValid;
    }

    private sealed class FakeUserAuthenticationStore : IUserAuthenticationStore
    {
        private readonly User? _user;

        public FakeUserAuthenticationStore(User? user = null)
        {
            _user = user;
        }

        public string? LastNormalizedEmail { get; private set; }
        public DateTime? LastLoginAt { get; private set; }
        public CancellationToken LastGetCancellationToken { get; private set; }
        public CancellationToken LastUpdateCancellationToken { get; private set; }

        public Task<User?> GetByEmailAsync(
            string normalizedEmail,
            CancellationToken cancellationToken = default)
        {
            LastNormalizedEmail = normalizedEmail;
            LastGetCancellationToken = cancellationToken;
            return Task.FromResult(
                _user is not null && _user.Email.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase)
                    ? _user
                    : null);
        }

        public Task UpdateLastLoginAsync(
            User user,
            DateTime lastLoginAt,
            CancellationToken cancellationToken = default)
        {
            LastLoginAt = lastLoginAt;
            LastUpdateCancellationToken = cancellationToken;
            user.LastLoginAt = lastLoginAt;
            return Task.CompletedTask;
        }
    }
}
