using HealthNexus.Infrastructure.Auth;

namespace HealthNexus.Infrastructure.Tests;

public class BcryptPasswordHashServiceTests
{
    [Fact]
    public void HashPassword_CreatesNonReversibleHashAndVerifiesCredentials()
    {
        var passwordHashService = new BcryptPasswordHashService();
        const string password = "correct horse battery staple";

        var passwordHash = passwordHashService.HashPassword(password);

        Assert.NotEqual(password, passwordHash);
        Assert.True(passwordHashService.VerifyPassword(password, passwordHash));
        Assert.False(passwordHashService.VerifyPassword("wrong password", passwordHash));
    }
}
