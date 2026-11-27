namespace HealthNexus.ApplicationLayer.Auth.DTOs;

public sealed class LoginResultDto
{
    public bool Succeeded { get; init; }
    public string Message { get; init; } = string.Empty;
    public int? UserId { get; init; }
    public string? FullName { get; init; }
    public string? Email { get; init; }
    public string? Role { get; init; }
}
