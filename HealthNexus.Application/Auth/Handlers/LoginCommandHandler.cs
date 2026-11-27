using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Auth.Commands;
using HealthNexus.ApplicationLayer.Auth.DTOs;

namespace HealthNexus.ApplicationLayer.Auth.Handlers;

public interface ILoginCommandHandler
{
    Task<LoginResultDto> HandleAsync(LoginCommand command, CancellationToken cancellationToken = default);
}

public sealed class LoginCommandHandler : ILoginCommandHandler
{
    private const string InvalidCredentialsMessage = "Invalid email or password.";
    private readonly IUserAuthenticationStore _userStore;
    private readonly IPasswordHashService _passwordHashService;

    public LoginCommandHandler(
        IUserAuthenticationStore userStore,
        IPasswordHashService passwordHashService)
    {
        _userStore = userStore;
        _passwordHashService = passwordHashService;
    }

    public async Task<LoginResultDto> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrEmpty(command.Password))
        {
            return InvalidCredentials();
        }

        var normalizedEmail = command.Email.Trim().ToUpperInvariant();
        var user = await _userStore.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null ||
            !user.IsActive ||
            !_passwordHashService.VerifyPassword(command.Password, user.PasswordHash) ||
            user.Id <= 0 ||
            string.IsNullOrWhiteSpace(user.FullName) ||
            user.Role?.Name is not ("Admin" or "Doctor" or "Nurse"))
        {
            return InvalidCredentials();
        }

        await _userStore.UpdateLastLoginAsync(user, DateTime.UtcNow, cancellationToken);

        return new LoginResultDto
        {
            Succeeded = true,
            Message = "Login successful.",
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role?.Name
        };
    }

    private static LoginResultDto InvalidCredentials() => new()
    {
        Succeeded = false,
        Message = InvalidCredentialsMessage
    };
}
