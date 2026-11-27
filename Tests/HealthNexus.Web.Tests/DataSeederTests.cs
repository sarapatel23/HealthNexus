using HealthNexus.Infrastructure.Auth;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Models;
using HealthNexus.Seeds;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Web.Tests;

public class DataSeederTests
{
    [Fact]
    public async Task DevelopmentRepairUpdatesOnlyThreeDemoPasswordHashes()
    {
        await using var context = CreateContext();
        var passwordHashService = new BcryptPasswordHashService();
        context.Users.AddRange(
            CreateUser(1, "Admin User", "admin@healthnexus.com", 1, "old-admin-hash"),
            CreateUser(2, "Dr. John Smith", "john.smith@healthnexus.com", 2, "old-doctor-hash"),
            CreateUser(7, "Nurse Sarah Johnson", "sarah.johnson@healthnexus.com", 3, "old-nurse-hash"),
            CreateUser(42, "Unrelated User", "unrelated@example.com", 2, "unrelated-original-hash"));
        context.Patients.Add(new Patient
        {
            Id = 1,
            FullName = "Patient To Preserve",
            DateOfBirth = new DateTime(1990, 1, 1),
            Gender = "Other",
            ContactNumber = "555-0001",
            Email = "patient@example.com",
            Address = "Preserved address",
            AssignedDoctorId = 42
        });
        await context.SaveChangesAsync();

        await DataSeeder.RepairDevelopmentDemoCredentialsAsync(
            context,
            passwordHashService,
            isDevelopment: true);

        var users = await context.Users.ToDictionaryAsync(user => user.Email);
        Assert.True(passwordHashService.VerifyPassword(
            DataSeeder.DevelopmentAdminPassword,
            users["admin@healthnexus.com"].PasswordHash));
        Assert.True(passwordHashService.VerifyPassword(
            DataSeeder.DevelopmentDoctorPassword,
            users["john.smith@healthnexus.com"].PasswordHash));
        Assert.True(passwordHashService.VerifyPassword(
            DataSeeder.DevelopmentNursePassword,
            users["sarah.johnson@healthnexus.com"].PasswordHash));
        Assert.Equal("unrelated-original-hash", users["unrelated@example.com"].PasswordHash);

        var patient = await context.Patients.SingleAsync();
        Assert.Equal("Patient To Preserve", patient.FullName);
        Assert.Equal(42, patient.AssignedDoctorId);
    }

    [Fact]
    public async Task ProductionRepairIsNoOp()
    {
        await using var context = CreateContext();
        var passwordHashService = new BcryptPasswordHashService();
        context.Users.Add(CreateUser(
            1,
            "Production Admin",
            "admin@healthnexus.com",
            1,
            "production-admin-hash"));
        await context.SaveChangesAsync();

        await DataSeeder.RepairDevelopmentDemoCredentialsAsync(
            context,
            passwordHashService,
            isDevelopment: false);

        var user = await context.Users.SingleAsync();
        Assert.Equal("production-admin-hash", user.PasswordHash);
    }

    [Fact]
    public async Task DevelopmentRepairPreservesDemoUserFieldsOtherThanPasswordHash()
    {
        await using var context = CreateContext();
        var passwordHashService = new BcryptPasswordHashService();
        var admin = CreateUser(
            1,
            "Admin Display Name",
            "admin@healthnexus.com",
            1,
            "old-hash");
        admin.IsActive = false;
        admin.LastLoginAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        context.Users.Add(admin);
        await context.SaveChangesAsync();

        await DataSeeder.RepairDevelopmentDemoCredentialsAsync(
            context,
            passwordHashService,
            isDevelopment: true);

        var repaired = await context.Users.SingleAsync();
        Assert.False(repaired.IsActive);
        Assert.Equal("Admin Display Name", repaired.FullName);
        Assert.Equal(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            repaired.LastLoginAt);
        Assert.True(passwordHashService.VerifyPassword(
            DataSeeder.DevelopmentAdminPassword,
            repaired.PasswordHash));
    }

    private static HealthNexusDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<HealthNexusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new HealthNexusDbContext(options);
    }

    private static User CreateUser(
        int id,
        string fullName,
        string email,
        int roleId,
        string passwordHash)
    {
        return new User
        {
            Id = id,
            FullName = fullName,
            Email = email,
            PasswordHash = passwordHash,
            RoleId = roleId,
            Role = null!,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
    }
}
