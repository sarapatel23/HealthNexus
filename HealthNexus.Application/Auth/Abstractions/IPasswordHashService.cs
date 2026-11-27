namespace HealthNexus.ApplicationLayer.Auth.Abstractions;

public interface IPasswordHashService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}
