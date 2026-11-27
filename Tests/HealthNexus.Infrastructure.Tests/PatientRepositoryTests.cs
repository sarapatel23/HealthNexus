using HealthNexus.Infrastructure.Data;
using HealthNexus.Infrastructure.Repositories;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;
using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Commands;
using HealthNexus.ApplicationLayer.Patients.Handlers;
using HealthNexus.Infrastructure.Audit;
using Microsoft.Extensions.Logging;

namespace HealthNexus.Infrastructure.Tests;

public class PatientRepositoryTests
{
    private sealed class RecordingLogRecord
    {
        public LogLevel Level { get; init; }
        public required string Message { get; init; }
        public required string Rendered { get; init; }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<RecordingLogRecord> Records { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Records.Add(new RecordingLogRecord
            {
                Level = logLevel,
                Message = state?.ToString() ?? string.Empty,
                Rendered = formatter(state, exception)
            });
        }
    }

    [Fact]
    public void PatientDataAudit_LogsOnlyAuditFieldsAndNotMedicalDetails()
    {
        var logger = new RecordingLogger<PatientDataAudit>();
        var audit = new PatientDataAudit(logger);

        audit.Record(
            action: "Create",
            entityType: "Patient",
            entityId: 7,
            actorUserId: 10,
            actorRole: "Admin",
            succeeded: true);

        var record = Assert.Single(logger.Records);
        Assert.Equal(LogLevel.Information, record.Level);
        Assert.Contains("Action=Create", record.Rendered);
        Assert.Contains("EntityType=Patient", record.Rendered);
        Assert.Contains("EntityId=7", record.Rendered);
        Assert.Contains("ActorUserId=10", record.Rendered);
        Assert.Contains("ActorRole=Admin", record.Rendered);
        Assert.Contains("Succeeded=True", record.Rendered);
        Assert.DoesNotContain("Alice Anderson", record.Rendered);
        Assert.DoesNotContain("Asthma", record.Rendered);
        Assert.DoesNotContain("password", record.Rendered, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FakeCurrentUserContext : ICurrentUserContext
    {
        private readonly CurrentUser _currentUser;

        public FakeCurrentUserContext(CurrentUser currentUser)
        {
            _currentUser = currentUser;
        }

        public Task<CurrentUser> GetCurrentUserAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_currentUser);
        }
    }

    [Fact]
    public async Task IsActiveDoctorAsync_RejectsInactiveAndInvalidDoctorAssignments()
    {
        var options = new DbContextOptionsBuilder<HealthNexusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new HealthNexusDbContext(options);
        var doctorRole = new Role { Id = 2, Name = "Doctor" };
        context.Users.Add(
            new User
            {
                Id = 42,
                FullName = "Dr. Inactive",
                Email = "inactive@example.com",
                PasswordHash = "hash",
                RoleId = 2,
                Role = doctorRole,
                IsActive = false
            });
        await context.SaveChangesAsync();

        var repository = new PatientRepository(context);

        Assert.False(await repository.IsActiveDoctorAsync(42));
        Assert.False(await repository.IsActiveDoctorAsync(999));
        Assert.False(await repository.IsActiveDoctorAsync(-1));
    }

    [Fact]
    public async Task Admin_CreatePatient_SavesAndRetrievesFromDatabase()
    {
        var options = new DbContextOptionsBuilder<HealthNexusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new HealthNexusDbContext(options);
        var adminRole = new Role { Id = 1, Name = "Admin" };
        var doctorRole = new Role { Id = 2, Name = "Doctor" };
        var admin = new User
        {
            Id = 10,
            FullName = "Admin",
            Email = "admin@example.com",
            PasswordHash = "hash",
            RoleId = adminRole.Id,
            Role = adminRole,
            IsActive = true
        };
        var doctor = new User
        {
            Id = 42,
            FullName = "Dr. Smith",
            Email = "smith@example.com",
            PasswordHash = "hash",
            RoleId = doctorRole.Id,
            Role = doctorRole,
            IsActive = true
        };
        context.Users.AddRange(admin, doctor);
        await context.SaveChangesAsync();

        var repository = new PatientRepository(context);
        var handler = new CreatePatientCommandHandler(
            repository,
            repository,
            new FakeCurrentUserContext(new CurrentUser(admin.Id, "Admin")));

        var result = await handler.HandleAsync(new CreatePatientCommand
        {
            FullName = "Alice Anderson",
            DateOfBirth = new DateTime(1990, 5, 10),
            Gender = "Female",
            ContactNumber = "555-1234",
            Address = "101 Oak Lane",
            AssignedDoctorId = doctor.Id,
            MedicalHistory = "Asthma"
        });

        var saved = await repository.GetByIdAsync(result.Id);

        Assert.NotNull(saved);
        Assert.Equal("Alice Anderson", saved.FullName);
        Assert.Equal(doctor.Id, saved.AssignedDoctorId);
        Assert.Equal("Asthma", saved.MedicalHistory);
        Assert.Equal(1, await context.Patients.CountAsync());
    }

    [Fact]
    public async Task GetActiveDoctorsAsync_ReturnsOnlyActiveDoctors()
    {
        var options = new DbContextOptionsBuilder<HealthNexusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new HealthNexusDbContext(options);
        var doctorRole = new Role { Id = 2, Name = "Doctor" };
        var nurseRole = new Role { Id = 3, Name = "Nurse" };
        context.Users.AddRange(
            new User
            {
                Id = 1,
                FullName = "Dr. Active",
                Email = "active@example.com",
                PasswordHash = "hash",
                RoleId = 2,
                Role = doctorRole,
                IsActive = true
            },
            new User
            {
                Id = 2,
                FullName = "Dr. Inactive",
                Email = "inactive@example.com",
                PasswordHash = "hash",
                RoleId = 2,
                Role = doctorRole,
                IsActive = false
            },
            new User
            {
                Id = 3,
                FullName = "Nurse User",
                Email = "nurse@example.com",
                PasswordHash = "hash",
                RoleId = 3,
                Role = nurseRole,
                IsActive = true
            });
        await context.SaveChangesAsync();

        var doctors = await new PatientRepository(context).GetActiveDoctorsAsync();

        var doctor = Assert.Single(doctors);
        Assert.Equal(1, doctor.Id);
        Assert.Equal("Dr. Active", doctor.FullName);
    }

    [Fact]
    public async Task GetPatientsWithDoctorAsync_FiltersByDoctorAndSearchTerm()
    {
        var options = new DbContextOptionsBuilder<HealthNexusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new HealthNexusDbContext(options);

        var doctor = new User
        {
            Id = 1,
            FullName = "Dr. Smith",
            Email = "doctor@healthnexus.com",
            PasswordHash = "hash",
            RoleId = 2,
            Role = new Role { Id = 2, Name = "Doctor" },
            IsActive = true
        };

        context.Users.Add(doctor);
        context.Patients.AddRange(
            new Patient
            {
                Id = 1,
                FullName = "Alice Anderson",
                DateOfBirth = new DateTime(1990, 5, 10),
                Gender = "Female",
                ContactNumber = "555-1111",
                Email = "alice@example.com",
                Address = "101 Oak Lane",
                MedicalHistory = "Asthma",
                AssignedDoctorId = doctor.Id,
                AssignedDoctor = doctor,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Patient
            {
                Id = 2,
                FullName = "Bob Brown",
                DateOfBirth = new DateTime(1978, 2, 22),
                Gender = "Male",
                ContactNumber = "555-2222",
                Email = "bob@example.com",
                Address = "202 Elm Street",
                MedicalHistory = "Hypertension",
                AssignedDoctorId = doctor.Id,
                AssignedDoctor = doctor,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });

        await context.SaveChangesAsync();

        var repository = new PatientRepository(context);

        var (patients, totalCount) = await repository.GetPatientsWithDoctorAsync(
            searchTerm: "Alice",
            assignedDoctorId: doctor.Id,
            pageNumber: 1,
            pageSize: 10);

        Assert.Equal(1, totalCount);
        Assert.Single(patients);
        Assert.Equal("Alice Anderson", patients[0].FullName);
        Assert.Equal("Dr. Smith", patients[0].AssignedDoctor!.FullName);
    }
}
