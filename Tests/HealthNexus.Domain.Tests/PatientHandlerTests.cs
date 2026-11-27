using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Commands;
using HealthNexus.ApplicationLayer.Patients.Handlers;
using HealthNexus.ApplicationLayer.Patients.Queries;
using HealthNexus.ApplicationLayer.Audit;
using HealthNexus.Models;
using Xunit;

namespace HealthNexus.Domain.Tests;

public class PatientHandlerTests
{
    [Fact]
    public async Task Admin_CanCreateAndPersistPatient()
    {
        var dataStore = new FakePatientDataStore();
        var doctorLookup = new FakeDoctorLookup();
        var patientAudit = new RecordingPatientDataAudit();
        var handler = new CreatePatientCommandHandler(
            dataStore,
            doctorLookup,
            FakeCurrentUserContext.Admin(),
            patientAudit);

        var result = await handler.HandleAsync(new CreatePatientCommand
        {
            FullName = " Alice Anderson ",
            DateOfBirth = new DateTime(1990, 5, 10),
            Gender = "Female",
            ContactNumber = "555-1234",
            Address = "101 Oak Lane",
            AssignedDoctorId = 2,
            MedicalHistory = "Asthma"
        });

        var savedPatient = Assert.Single(dataStore.AddedPatients);
        Assert.Equal("Alice Anderson", result.FullName);
        Assert.Equal("Alice Anderson", savedPatient.FullName);
        Assert.Equal("Asthma", savedPatient.MedicalHistory);
        Assert.Equal(1, doctorLookup.LookupCount);
        var audit = Assert.Single(patientAudit.Records);
        Assert.Equal("Create", audit.Action);
        Assert.Equal("Patient", audit.EntityType);
        Assert.True(audit.Succeeded);
        Assert.NotNull(audit.ActorUserId);
        Assert.Equal("Admin", audit.ActorRole);
        Assert.DoesNotContain("Alice Anderson", audit.ToString());
        Assert.DoesNotContain("Asthma", audit.ToString());
    }

    [Fact]
    public async Task Create_WithInactiveDoctor_ThrowsWithoutPersisting()
    {
        var dataStore = new FakePatientDataStore();
        var patientAudit = new RecordingPatientDataAudit();
        var handler = new CreatePatientCommandHandler(
            dataStore,
            new FakeDoctorLookup { IsActive = false },
            FakeCurrentUserContext.Admin(),
            patientAudit);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.HandleAsync(ValidCreateCommand()));

        Assert.Contains("not an active doctor", exception.Message);
        Assert.Empty(dataStore.AddedPatients);
        Assert.DoesNotContain(patientAudit.Records, audit => audit.Succeeded);
    }

    [Fact]
    public async Task Update_WithInactiveDoctor_ThrowsWithoutUpdatingPatient()
    {
        var patient = CreatePatient();
        patient.Id = 7;
        var dataStore = new FakePatientDataStore(patient);
        var handler = new UpdatePatientCommandHandler(
            dataStore,
            new FakeDoctorLookup { IsActive = false },
            FakeCurrentUserContext.Admin());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.HandleAsync(ValidUpdateCommand()));

        Assert.Contains("not an active doctor", exception.Message);
        Assert.Null(dataStore.UpdatedPatient);
        Assert.Equal("Alice Anderson", patient.FullName);
    }

    [Fact]
    public async Task Create_WithInvalidCommand_ThrowsBeforeDoctorLookup()
    {
        var doctorLookup = new FakeDoctorLookup();
        var patientAudit = new RecordingPatientDataAudit();
        var handler = new CreatePatientCommandHandler(
            new FakePatientDataStore(),
            doctorLookup,
            FakeCurrentUserContext.Admin(),
            patientAudit);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.HandleAsync(ValidCreateCommand() with { FullName = " " }));

        Assert.Equal(0, doctorLookup.LookupCount);
        Assert.DoesNotContain(patientAudit.Records, audit => audit.Succeeded);
    }

    [Theory]
    [InlineData("", "1990-05-10", "Female", "555-1234", "101 Oak Lane", 2, "fullName")]
    [InlineData("Alice Anderson", "0001-01-01", "Female", "555-1234", "101 Oak Lane", 2, "dateOfBirth")]
    [InlineData("Alice Anderson", "1990-05-10", "", "555-1234", "101 Oak Lane", 2, "gender")]
    [InlineData("Alice Anderson", "1990-05-10", "Female", "", "101 Oak Lane", 2, "contactNumber")]
    [InlineData("Alice Anderson", "1990-05-10", "Female", "555-1234", "", 2, "address")]
    [InlineData("Alice Anderson", "1990-05-10", "Female", "555-1234", "101 Oak Lane", 0, "assignedDoctorId")]
    public async Task Create_WithInvalidPatientData_ThrowsBeforeDoctorLookup(
        string fullName,
        string dateText,
        string gender,
        string contactNumber,
        string address,
        int assignedDoctorId,
        string expectedParamName)
    {
        var doctorLookup = new FakeDoctorLookup();
        var handler = new CreatePatientCommandHandler(
            new FakePatientDataStore(),
            doctorLookup,
            FakeCurrentUserContext.Admin());
        var command = ValidCreateCommand() with
        {
            FullName = fullName,
            DateOfBirth = DateTime.TryParse(dateText, out var date) ? date : default,
            Gender = gender,
            ContactNumber = contactNumber,
            Address = address,
            AssignedDoctorId = assignedDoctorId
        };

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.HandleAsync(command));

        Assert.Equal(expectedParamName, exception.ParamName);
        Assert.Equal(0, doctorLookup.LookupCount);
    }

    [Fact]
    public async Task Update_WithExistingPatient_UsesDomainUpdateAndPersists()
    {
        var patient = CreatePatient();
        patient.Id = 7;
        var dataStore = new FakePatientDataStore(patient);
        var handler = new UpdatePatientCommandHandler(dataStore, new FakeDoctorLookup(), FakeCurrentUserContext.Admin());

        var result = await handler.HandleAsync(new UpdatePatientCommand
        {
            Id = 7,
            FullName = "Alice Updated",
            DateOfBirth = new DateTime(1991, 6, 11),
            Gender = "Female",
            ContactNumber = "555-9876",
            Address = "202 Pine Road",
            AssignedDoctorId = 3,
            MedicalHistory = "Hypertension"
        });

        Assert.Equal("Alice Updated", patient.FullName);
        Assert.Equal(new DateTime(1991, 6, 11), patient.DateOfBirth);
        Assert.Equal(3, patient.AssignedDoctorId);
        Assert.Equal("Hypertension", patient.MedicalHistory);
        Assert.Same(patient, dataStore.UpdatedPatient);
        Assert.Equal(patient.FullName, result.FullName);
    }

    [Fact]
    public async Task Update_WithMissingPatient_Throws()
    {
        var handler = new UpdatePatientCommandHandler(
            new FakePatientDataStore(),
            new FakeDoctorLookup(),
            FakeCurrentUserContext.Admin());

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            handler.HandleAsync(ValidUpdateCommand()));
    }

    [Fact]
    public async Task Delete_WithExistingPatientAndNoRelatedRecords_DeletesAndReturnsSuccess()
    {
        var patient = CreatePatient();
        patient.Id = 8;
        var dataStore = new FakePatientDataStore(patient);
        var handler = new DeletePatientCommandHandler(dataStore, FakeCurrentUserContext.Admin());

        var result = await handler.HandleAsync(new DeletePatientCommand(8));

        Assert.True(result.Deleted);
        Assert.Equal(8, dataStore.DeletedPatientId);
    }

    [Fact]
    public async Task Delete_WithRelatedRecords_ThrowsAndDoesNotDelete()
    {
        var patient = CreatePatient();
        patient.Id = 9;
        var dataStore = new FakePatientDataStore(patient)
        {
            HasRelatedRecords = true
        };
        var handler = new DeletePatientCommandHandler(dataStore, FakeCurrentUserContext.Admin());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.HandleAsync(new DeletePatientCommand(9)));

        Assert.Contains("related medical records", exception.Message);
        Assert.Null(dataStore.DeletedPatientId);
    }

    [Fact]
    public async Task Delete_WithMissingPatient_ReturnsFailureWithoutDeleting()
    {
        var dataStore = new FakePatientDataStore();
        var handler = new DeletePatientCommandHandler(dataStore, FakeCurrentUserContext.Admin());

        var result = await handler.HandleAsync(new DeletePatientCommand(8));

        Assert.False(result.Deleted);
        Assert.Null(dataStore.DeletedPatientId);
    }

    [Fact]
    public async Task Get_ReturnsMappedPatientResults()
    {
        var patient = CreatePatient();
        patient.Id = 9;
        patient.AssignedDoctor = new User { FullName = "Dr. Smith" };
        var handler = new GetPatientsQueryHandler(new FakePatientDataStore(patient), FakeCurrentUserContext.Admin());

        var result = await handler.HandleAsync(new GetPatientsQuery());

        var mappedPatient = Assert.Single(result.Patients);
        Assert.Equal(9, mappedPatient.Id);
        Assert.Equal("Alice Anderson", mappedPatient.FullName);
        Assert.Equal("Dr. Smith", mappedPatient.AssignedDoctorName);
    }

    [Fact]
    public async Task GetPatients_NormalizesPaginationAndMapsTheUiListResult()
    {
        var firstPatient = CreatePatient();
        firstPatient.Id = 1;
        firstPatient.AssignedDoctor = new User { FullName = "Dr. Smith" };
        var secondPatient = CreatePatient();
        secondPatient.Id = 2;
        secondPatient.FullName = "Bob Brown";
        secondPatient.AssignedDoctorId = 3;

        var dataStore = new FakePatientDataStore(firstPatient, secondPatient);
        var handler = new GetPatientsQueryHandler(dataStore, FakeCurrentUserContext.Admin());

        var result = await handler.HandleAsync(new GetPatientsQuery(
            SearchTerm: "Alice",
            AssignedDoctorId: 2,
            PageNumber: 0,
            PageSize: 0));

        var mappedPatient = Assert.Single(result.Patients);
        Assert.Equal("Alice Anderson", mappedPatient.FullName);
        Assert.Equal("Dr. Smith", mappedPatient.AssignedDoctorName);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(1, result.PageSize);
        Assert.Equal("Alice", dataStore.LastSearchTerm);
        Assert.Equal(2, dataStore.LastAssignedDoctorId);
        Assert.Equal(1, dataStore.LastPageNumber);
        Assert.Equal(1, dataStore.LastPageSize);
    }

    [Fact]
    public async Task GetById_WithExistingPatient_ReturnsMappedPatient()
    {
        var patient = CreatePatient();
        patient.Id = 11;
        patient.AssignedDoctor = new User { FullName = "Dr. Jones" };
        var handler = new GetPatientByIdQueryHandler(new FakePatientDataStore(patient), FakeCurrentUserContext.Admin());

        var result = await handler.HandleAsync(new GetPatientByIdQuery(11));

        Assert.NotNull(result.Patient);
        Assert.Equal(11, result.Patient!.Id);
        Assert.Equal("Dr. Jones", result.Patient.AssignedDoctorName);
    }

    [Fact]
    public async Task GetById_WithMissingPatient_ReturnsNullResult()
    {
        var handler = new GetPatientByIdQueryHandler(new FakePatientDataStore(), FakeCurrentUserContext.Admin());

        var result = await handler.HandleAsync(new GetPatientByIdQuery(999));

        Assert.Null(result.Patient);
    }

    [Fact]
    public async Task Doctor_CanOnlyListAndReadAssignedPatients()
    {
        var assignedPatient = CreatePatient();
        assignedPatient.Id = 1;
        assignedPatient.AssignedDoctorId = 42;
        var otherPatient = CreatePatient();
        otherPatient.Id = 2;
        otherPatient.AssignedDoctorId = 77;
        var dataStore = new FakePatientDataStore(assignedPatient, otherPatient);
        var currentUser = new FakeCurrentUserContext(new CurrentUser(42, "Doctor"));

        var list = await new GetPatientsQueryHandler(dataStore, currentUser)
            .HandleAsync(new GetPatientsQuery());
        var details = await new GetPatientByIdQueryHandler(dataStore, currentUser)
            .HandleAsync(new GetPatientByIdQuery(2));

        Assert.Equal(new[] { 1 }, list.Patients.Select(patient => patient.Id));
        Assert.Equal(42, dataStore.LastAssignedDoctorId);
        Assert.Null(details.Patient);
    }

    [Fact]
    public async Task Nurse_CannotReadPatientDataWithoutCareAssignment()
    {
        var dataStore = new FakePatientDataStore(CreatePatient());
        var currentUser = new FakeCurrentUserContext(new CurrentUser(99, "Nurse"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new GetPatientsQueryHandler(dataStore, currentUser)
                .HandleAsync(new GetPatientsQuery()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new GetPatientByIdQueryHandler(dataStore, currentUser)
                .HandleAsync(new GetPatientByIdQuery(1)));
    }

    [Fact]
    public async Task PatientHandlers_PropagateCancellationTokenThroughAuthorizationAndPersistence()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var patient = CreatePatient();
        patient.Id = 7;
        var dataStore = new FakePatientDataStore(patient);
        var currentUser = FakeCurrentUserContext.Admin();
        var doctorLookup = new FakeDoctorLookup();

        await new CreatePatientCommandHandler(dataStore, doctorLookup, currentUser)
            .HandleAsync(ValidCreateCommand(), cancellationToken);
        Assert.Equal(cancellationToken, currentUser.LastCancellationToken);
        Assert.Equal(cancellationToken, doctorLookup.LastCancellationToken);
        Assert.Equal(cancellationToken, dataStore.LastAddCancellationToken);

        await new UpdatePatientCommandHandler(dataStore, doctorLookup, currentUser)
            .HandleAsync(ValidUpdateCommand(), cancellationToken);
        Assert.Equal(cancellationToken, dataStore.LastGetByIdCancellationToken);
        Assert.Equal(cancellationToken, doctorLookup.LastCancellationToken);
        Assert.Equal(cancellationToken, dataStore.LastUpdateCancellationToken);

        await new DeletePatientCommandHandler(dataStore, currentUser)
            .HandleAsync(new DeletePatientCommand(7), cancellationToken);
        Assert.Equal(cancellationToken, dataStore.LastHasRelatedRecordsCancellationToken);
        Assert.Equal(cancellationToken, dataStore.LastDeleteCancellationToken);

        await new GetPatientByIdQueryHandler(dataStore, currentUser)
            .HandleAsync(new GetPatientByIdQuery(7), cancellationToken);
        Assert.Equal(cancellationToken, dataStore.LastGetByIdCancellationToken);

        await new GetPatientsQueryHandler(dataStore, currentUser)
            .HandleAsync(new GetPatientsQuery(), cancellationToken);
        Assert.Equal(cancellationToken, dataStore.LastGetPatientsCancellationToken);
        Assert.Equal(cancellationToken, currentUser.LastCancellationToken);
    }

    [Theory]
    [InlineData("Doctor", 42)]
    [InlineData("Nurse", 99)]
    public async Task DoctorOrNurse_CannotCreatePatientRecords(string role, int userId)
    {
        var dataStore = new FakePatientDataStore(CreatePatient());
        var currentUser = new FakeCurrentUserContext(new CurrentUser(userId, role));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new CreatePatientCommandHandler(dataStore, new FakeDoctorLookup(), currentUser)
                .HandleAsync(ValidCreateCommand()));

        Assert.Empty(dataStore.AddedPatients);
    }

    [Theory]
    [InlineData("Doctor", 42)]
    [InlineData("Nurse", 99)]
    public async Task DoctorOrNurse_CannotUpdateOrDeletePatientRecords(string role, int userId)
    {
        var dataStore = new FakePatientDataStore(CreatePatient());
        var currentUser = new FakeCurrentUserContext(new CurrentUser(userId, role));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new UpdatePatientCommandHandler(dataStore, new FakeDoctorLookup(), currentUser)
                .HandleAsync(ValidUpdateCommand()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new DeletePatientCommandHandler(dataStore, currentUser)
                .HandleAsync(new DeletePatientCommand(1)));

        Assert.Empty(dataStore.AddedPatients);
        Assert.Null(dataStore.UpdatedPatient);
        Assert.Null(dataStore.DeletedPatientId);
    }

    [Fact]
    public async Task GetActiveDoctors_AdminCanLoadDoctors()
    {
        var doctorLookup = new FakeDoctorLookup();
        var handler = new GetActiveDoctorsQueryHandler(
            doctorLookup,
            FakeCurrentUserContext.Admin());

        var doctors = await handler.HandleAsync(new GetActiveDoctorsQuery());

        Assert.Empty(doctors);
        Assert.Equal(1, doctorLookup.LookupCount);
    }

    [Fact]
    public async Task GetActiveDoctors_NurseIsDenied()
    {
        var handler = new GetActiveDoctorsQueryHandler(
            new FakeDoctorLookup(),
            new FakeCurrentUserContext(new CurrentUser(99, "Nurse")));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.HandleAsync(new GetActiveDoctorsQuery()));
    }

    private static CreatePatientCommand ValidCreateCommand() => new()
    {
        FullName = "Alice Anderson",
        DateOfBirth = new DateTime(1990, 5, 10),
        Gender = "Female",
        ContactNumber = "555-1234",
        Address = "101 Oak Lane",
        AssignedDoctorId = 2
    };

    private static UpdatePatientCommand ValidUpdateCommand() => new()
    {
        Id = 7,
        FullName = "Alice Updated",
        DateOfBirth = new DateTime(1991, 6, 11),
        Gender = "Female",
        ContactNumber = "555-9876",
        Address = "202 Pine Road",
        AssignedDoctorId = 3
    };

    private static Patient CreatePatient() => Patient.Create(
        "Alice Anderson",
        new DateTime(1990, 5, 10),
        "Female",
        "555-1234",
        "101 Oak Lane",
        2);

    private sealed class FakeDoctorLookup : IDoctorLookup
    {
        public bool IsActive { get; init; } = true;
        public int LookupCount { get; private set; }
        public CancellationToken LastCancellationToken { get; private set; }

        public Task<bool> IsActiveDoctorAsync(int userId, CancellationToken cancellationToken = default)
        {
            LookupCount++;
            LastCancellationToken = cancellationToken;
            return Task.FromResult(IsActive);
        }

        public Task<IReadOnlyList<HealthNexus.ApplicationLayer.Patients.DTOs.ActiveDoctorDto>>
            GetActiveDoctorsAsync(CancellationToken cancellationToken = default)
        {
            LookupCount++;
            LastCancellationToken = cancellationToken;
            return Task.FromResult<IReadOnlyList<HealthNexus.ApplicationLayer.Patients.DTOs.ActiveDoctorDto>>(
                Array.Empty<HealthNexus.ApplicationLayer.Patients.DTOs.ActiveDoctorDto>());
        }
    }

    private sealed class RecordingAuditRecord
    {
        public required string Action { get; init; }
        public required string EntityType { get; init; }
        public int? EntityId { get; init; }
        public int? ActorUserId { get; init; }
        public string? ActorRole { get; init; }
        public bool Succeeded { get; init; }

        public override string ToString() =>
            $"{Action}|{EntityType}|{EntityId}|{ActorUserId}|{ActorRole}|{Succeeded}";
    }

    private sealed class RecordingPatientDataAudit : IPatientDataAudit
    {
        public List<RecordingAuditRecord> Records { get; } = new();

        public void Record(
            string action,
            string entityType,
            int? entityId,
            int? actorUserId,
            string? actorRole,
            bool succeeded)
        {
            Records.Add(new RecordingAuditRecord
            {
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                ActorUserId = actorUserId,
                ActorRole = actorRole,
                Succeeded = succeeded
            });
        }
    }

    private sealed class FakeCurrentUserContext : ICurrentUserContext
    {
        private readonly CurrentUser _currentUser;

        public FakeCurrentUserContext(CurrentUser? currentUser = null)
        {
            _currentUser = currentUser ?? new CurrentUser(1, "Admin");
        }

        public static FakeCurrentUserContext Admin() => new();
        public CancellationToken LastCancellationToken { get; private set; }

        public Task<CurrentUser> GetCurrentUserAsync(CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            return Task.FromResult(_currentUser);
        }
    }

    private sealed class FakePatientDataStore : IPatientDataStore
    {
        private readonly List<Patient> _patients;

        public FakePatientDataStore(params Patient[] patients)
        {
            _patients = patients.ToList();
        }

        public List<Patient> AddedPatients { get; } = new();
        public Patient? UpdatedPatient { get; private set; }
        public int? DeletedPatientId { get; private set; }
        public bool HasRelatedRecords { get; set; }
        public string? LastSearchTerm { get; private set; }
        public int? LastAssignedDoctorId { get; private set; }
        public int LastPageNumber { get; private set; }
        public int LastPageSize { get; private set; }
        public CancellationToken LastGetByIdCancellationToken { get; private set; }
        public CancellationToken LastAddCancellationToken { get; private set; }
        public CancellationToken LastUpdateCancellationToken { get; private set; }
        public CancellationToken LastDeleteCancellationToken { get; private set; }
        public CancellationToken LastHasRelatedRecordsCancellationToken { get; private set; }
        public CancellationToken LastGetPatientsCancellationToken { get; private set; }

        public Task<Patient?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            LastGetByIdCancellationToken = cancellationToken;
            return Task.FromResult(_patients.FirstOrDefault(patient => patient.Id == id));
        }

        public Task<Patient> AddAsync(Patient patient, CancellationToken cancellationToken = default)
        {
            LastAddCancellationToken = cancellationToken;
            patient.Id = _patients.Count == 0 ? 1 : _patients.Max(existing => existing.Id) + 1;
            _patients.Add(patient);
            AddedPatients.Add(patient);
            return Task.FromResult(patient);
        }

        public Task<Patient> UpdateAsync(Patient patient, CancellationToken cancellationToken = default)
        {
            LastUpdateCancellationToken = cancellationToken;
            UpdatedPatient = patient;
            return Task.FromResult(patient);
        }

        public Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            LastDeleteCancellationToken = cancellationToken;
            DeletedPatientId = id;
            _patients.RemoveAll(patient => patient.Id == id);
            return Task.CompletedTask;
        }

        public Task<bool> HasRelatedRecordsAsync(
            int patientId,
            CancellationToken cancellationToken = default)
        {
            LastHasRelatedRecordsCancellationToken = cancellationToken;
            return Task.FromResult(HasRelatedRecords);
        }

        public Task<(List<Patient> Patients, int TotalCount)> GetPatientsWithDoctorAsync(
            string? searchTerm = null,
            int? assignedDoctorId = null,
            int pageNumber = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            LastGetPatientsCancellationToken = cancellationToken;
            LastSearchTerm = searchTerm;
            LastAssignedDoctorId = assignedDoctorId;
            LastPageNumber = pageNumber;
            LastPageSize = pageSize;

            var filteredPatients = _patients
                .Where(patient =>
                    string.IsNullOrWhiteSpace(searchTerm) ||
                    patient.FullName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    patient.ContactNumber.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    patient.Email.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                .Where(patient => !assignedDoctorId.HasValue || patient.AssignedDoctorId == assignedDoctorId.Value)
                .ToList();
            var patients = filteredPatients
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();
            return Task.FromResult((patients, filteredPatients.Count));
        }
    }
}
