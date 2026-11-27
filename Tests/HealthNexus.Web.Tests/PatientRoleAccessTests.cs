using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Appointments.DTOs;
using HealthNexus.ApplicationLayer.Appointments.Services;
using HealthNexus.ApplicationLayer.Billing.DTOs;
using HealthNexus.ApplicationLayer.Billing.Services;
using HealthNexus.ApplicationLayer.Equipment.DTOs;
using HealthNexus.ApplicationLayer.Equipment.Services;
using HealthNexus.ApplicationLayer.MedicalRecords.DTOs;
using HealthNexus.ApplicationLayer.MedicalRecords.Services;
using HealthNexus.ApplicationLayer.Rooms.DTOs;
using HealthNexus.ApplicationLayer.Rooms.Services;
using HealthNexus.ApplicationLayer.Reports.DTOs;
using HealthNexus.ApplicationLayer.Reports.Services;
using HealthNexus.ApplicationLayer.Treatments.DTOs;
using HealthNexus.ApplicationLayer.Treatments.Services;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Infrastructure.Repositories;
using HealthNexus.Models;
using HealthNexus.Services;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Web.Tests;

public class PatientRoleAccessTests
{
    [Fact]
    public async Task Admin_CanReadAnyPatient()
    {
        await using var context = CreateContext();
        var authorization = new PatientDataAuthorization(
            new FakeCurrentUserContext(new CurrentUser(1, "Admin")),
            context);

        await authorization.RequirePatientReadAsync(999);
        await authorization.RequireCareWriteAsync(999);
        await authorization.RequireAdminAsync();
    }

    [Fact]
    public async Task Doctor_CanReadAssignedPatient_ButNotAnotherDoctorsPatient()
    {
        await using var context = CreateContext();
        context.Patients.AddRange(
            CreatePatient(1, assignedDoctorId: 42),
            CreatePatient(2, assignedDoctorId: 77));
        await context.SaveChangesAsync();
        var authorization = new PatientDataAuthorization(
            new FakeCurrentUserContext(new CurrentUser(42, "Doctor")),
            context);

        await authorization.RequirePatientReadAsync(1);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            authorization.RequirePatientReadAsync(2));
    }

    [Fact]
    public async Task Nurse_IsDeniedPatientDataUntilCareAssignmentExists()
    {
        await using var context = CreateContext();
        context.Patients.Add(CreatePatient(1, assignedDoctorId: 42));
        await context.SaveChangesAsync();
        var authorization = new PatientDataAuthorization(
            new FakeCurrentUserContext(new CurrentUser(99, "Nurse")),
            context);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            authorization.RequirePatientReadAsync(1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            authorization.GetDoctorScopeAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            authorization.RequireCareWriteAsync(1));
    }

    [Fact]
    public async Task MedicalRecordService_ReturnsOnlyAssignedPatientsAndRejectsOutOfScopeWrites()
    {
        await using var context = CreateContext();
        var assignedPatient = CreatePatient(1, assignedDoctorId: 42);
        var otherPatient = CreatePatient(2, assignedDoctorId: 77);
        var doctor = new User { Id = 42, FullName = "Doctor", Email = "doctor@example.com", PasswordHash = "hash" };
        var otherDoctor = CreateDoctor(77);
        context.Patients.AddRange(assignedPatient, otherPatient);
        context.Users.AddRange(doctor, otherDoctor);
        context.MedicalRecords.AddRange(
            CreateMedicalRecord(1, assignedPatient, doctor),
            CreateMedicalRecord(2, otherPatient, doctor));
        await context.SaveChangesAsync();
        var service = new MedicalRecordService(
            new MedicalRecordRepository(context),
            new PatientRepository(context),
            new FakeCurrentUserContext(new CurrentUser(42, "Doctor")));

        var records = await service.GetAllMedicalRecordsAsync();
        Assert.Equal(new[] { 1 }, records.Select(record => record.PatientId));
        Assert.Equal(new[] { 1 }, (await service.GetRecordsByDoctorAsync(77)).Select(record => record.PatientId));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GetRecordsByPatientAsync(2));

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.AddRecordAsync(new MedicalRecordDto
            {
                PatientId = 2,
                DoctorId = 77,
                RecordDate = DateTime.UtcNow,
                Diagnosis = "Not allowed",
                Treatment = "Not allowed",
                Notes = string.Empty,
                Status = "Active"
            }));
        Assert.Contains("not permitted", exception.Message);
        Assert.Equal(2, await context.MedicalRecords.CountAsync());

        var createdRecord = await service.AddRecordAsync(new MedicalRecordDto
        {
            PatientId = 1,
            DoctorId = 77,
            RecordDate = DateTime.UtcNow,
            Diagnosis = "Allowed diagnosis",
            Treatment = "Allowed treatment",
            Notes = string.Empty,
            Status = "Active"
        });
        Assert.Equal(42, createdRecord.DoctorId);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.UpdateRecordAsync(new MedicalRecordDto
            {
                Id = 1,
                PatientId = 2,
                RecordDate = DateTime.UtcNow,
                Diagnosis = "Moved diagnosis",
                Treatment = "Moved treatment",
                Notes = string.Empty,
                Status = "Active"
            }));
    }

    [Fact]
    public async Task MedicalRecordService_DeniesNursesAndAllowsAdminToReadAllPatients()
    {
        await using var context = CreateContext();
        var firstPatient = CreatePatient(1, assignedDoctorId: 42);
        var secondPatient = CreatePatient(2, assignedDoctorId: 77);
        var doctor = CreateDoctor(42);
        var otherDoctor = CreateDoctor(77);
        context.Patients.AddRange(firstPatient, secondPatient);
        context.Users.AddRange(doctor, otherDoctor);
        context.MedicalRecords.AddRange(
            CreateMedicalRecord(1, firstPatient, doctor),
            CreateMedicalRecord(2, secondPatient, otherDoctor));
        await context.SaveChangesAsync();

        var repository = new MedicalRecordRepository(context);
        var patientStore = new PatientRepository(context);
        var nurseService = new MedicalRecordService(
            repository,
            patientStore,
            new FakeCurrentUserContext(new CurrentUser(99, "Nurse")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.GetAllMedicalRecordsAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.GetRecordsByPatientAsync(1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.AddRecordAsync(new MedicalRecordDto()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.DeleteRecordAsync(1));

        var adminService = new MedicalRecordService(
            repository,
            patientStore,
            new FakeCurrentUserContext(new CurrentUser(1, "Admin")));
        Assert.Equal(2, (await adminService.GetAllMedicalRecordsAsync()).Count);
        await adminService.AddRecordAsync(new MedicalRecordDto
        {
            PatientId = 1,
            RecordDate = DateTime.UtcNow,
            Diagnosis = "Admin diagnosis",
            Treatment = "Admin treatment",
            Notes = string.Empty,
            Status = "Active"
        });
        Assert.Equal(3, await context.MedicalRecords.CountAsync());
        await adminService.DeleteRecordAsync(1);
        Assert.Equal(2, await context.MedicalRecords.CountAsync());
    }

    [Fact]
    public async Task AppointmentService_ScopesDoctorReadsAndDeniesNurseAndDoctorWrites()
    {
        await using var context = CreateContext();
        var assignedPatient = CreatePatient(1, assignedDoctorId: 42);
        var otherPatient = CreatePatient(2, assignedDoctorId: 77);
        var doctor = CreateDoctor(42);
        var otherDoctor = CreateDoctor(77);
        context.Patients.AddRange(assignedPatient, otherPatient);
        context.Users.AddRange(doctor, otherDoctor);
        context.Appointments.AddRange(
            CreateAppointment(1, assignedPatient, doctor),
            CreateAppointment(2, otherPatient, otherDoctor));
        await context.SaveChangesAsync();
        var appointmentRepository = new AppointmentRepository(context);
        var patientRepository = new PatientRepository(context);
        var doctorService = new AppointmentService(
            appointmentRepository,
            patientRepository,
            new FakeCurrentUserContext(new CurrentUser(42, "Doctor")));

        var doctorAppointments = await doctorService.GetAllAppointmentsAsync();
        Assert.Equal(new[] { 1 }, doctorAppointments.Select(appointment => appointment.PatientId));
        Assert.Single(await doctorService.GetAppointmentsByDoctorAsync(77));
        Assert.Null(await doctorService.GetAppointmentByIdAsync(2));
        Assert.Single(await doctorService.GetAppointmentsByPatientAsync(1));
        Assert.Single(await doctorService.GetUpcomingAppointmentsAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.GetAppointmentsByPatientAsync(2));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.AddAppointmentAsync(new AppointmentDto()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.UpdateAppointmentAsync(new AppointmentDto { Id = 1 }));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.DeleteAppointmentAsync(1));

        var nurseService = new AppointmentService(
            appointmentRepository,
            patientRepository,
            new FakeCurrentUserContext(new CurrentUser(99, "Nurse")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.GetAllAppointmentsAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.GetAppointmentsByPatientAsync(1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.GetUpcomingAppointmentsAsync());
    }

    [Fact]
    public async Task AppointmentService_AllowsAdminToManageAndBindsAppointmentDoctorFromPatient()
    {
        await using var context = CreateContext();
        var patient = CreatePatient(1, assignedDoctorId: 42);
        var doctor = CreateDoctor(42);
        context.Patients.Add(patient);
        context.Users.Add(doctor);
        await context.SaveChangesAsync();

        var service = new AppointmentService(
            new AppointmentRepository(context),
            new PatientRepository(context),
            new FakeCurrentUserContext(new CurrentUser(1, "Admin")));

        var added = await service.AddAppointmentAsync(new AppointmentDto
        {
            PatientId = 1,
            DoctorId = 999,
            AppointmentDate = DateTime.UtcNow.AddDays(1),
            Duration = TimeSpan.FromMinutes(30),
            Status = "Scheduled",
            Reason = "Check-up"
        });
        Assert.Equal(42, added.DoctorId);
        Assert.Equal("Doctor 42", added.DoctorName);

        var updated = await service.UpdateAppointmentAsync(new AppointmentDto
        {
            Id = added.Id,
            PatientId = 999,
            DoctorId = 999,
            AppointmentDate = DateTime.UtcNow.AddDays(2),
            Duration = TimeSpan.FromMinutes(45),
            Status = "Completed",
            Reason = "Follow-up"
        });
        Assert.Equal(1, updated.PatientId);
        Assert.Equal(42, updated.DoctorId);
        Assert.Equal(TimeSpan.FromMinutes(45), updated.Duration);

        await service.DeleteAppointmentAsync(added.Id);
        Assert.Empty(await context.Appointments.ToListAsync());
    }

    [Fact]
    public async Task BillService_ScopesDoctorReadsAndDeniesDoctorAndNurseWrites()
    {
        await using var context = CreateContext();
        var assignedPatient = CreatePatient(1, assignedDoctorId: 42);
        var otherPatient = CreatePatient(2, assignedDoctorId: 77);
        var doctor = CreateDoctor(42);
        var otherDoctor = CreateDoctor(77);
        context.Patients.AddRange(assignedPatient, otherPatient);
        context.Users.AddRange(doctor, otherDoctor);
        context.Bills.AddRange(
            CreateBill(1, assignedPatient, "BILL-001"),
            CreateBill(2, otherPatient, "BILL-002"));
        await context.SaveChangesAsync();

        var repository = new BillRepository(context);
        var patientRepository = new PatientRepository(context);
        var treatmentRepository = new TreatmentRepository(context);
        var doctorService = new BillService(
            repository,
            patientRepository,
            treatmentRepository,
            new FakeCurrentUserContext(new CurrentUser(42, "Doctor")));

        Assert.Equal(new[] { 1 }, (await doctorService.GetAllBillsAsync()).Select(bill => bill.PatientId));
        Assert.Null(await doctorService.GetBillByIdAsync(2));
        Assert.Single(await doctorService.GetBillsByPatientAsync(1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.GetBillsByPatientAsync(2));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.AddBillAsync(new BillDto()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.UpdateBillAsync(new BillDto { Id = 1 }));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.DeleteBillAsync(1));

        var nurseService = new BillService(
            repository,
            patientRepository,
            treatmentRepository,
            new FakeCurrentUserContext(new CurrentUser(99, "Nurse")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.GetAllBillsAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.GetBillsByPatientAsync(1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.AddBillAsync(new BillDto()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.UpdateBillAsync(new BillDto()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.DeleteBillAsync(1));
    }

    [Fact]
    public async Task BillService_AllowsAdminToManageBillsAndRejectsTreatmentForDifferentPatient()
    {
        await using var context = CreateContext();
        var patient = CreatePatient(1, assignedDoctorId: 42);
        var otherPatient = CreatePatient(2, assignedDoctorId: 77);
        var doctor = CreateDoctor(42);
        var otherDoctor = CreateDoctor(77);
        context.Patients.AddRange(patient, otherPatient);
        context.Users.AddRange(doctor, otherDoctor);
        var treatment = CreateTreatment(1, patient, doctor);
        context.Treatments.Add(treatment);
        context.Bills.Add(CreateBill(1, otherPatient, "BILL-OTHER"));
        context.Bills.Add(CreateBill(2, patient, "BILL-PATIENT"));
        await context.SaveChangesAsync();

        var service = new BillService(
            new BillRepository(context),
            new PatientRepository(context),
            new TreatmentRepository(context),
            new FakeCurrentUserContext(new CurrentUser(1, "Admin")));
        Assert.Equal(2, (await service.GetAllBillsAsync()).Count);
        Assert.NotNull(await service.GetBillByIdAsync(1));
        var billToCreate = ValidBill(patient.Id);
        billToCreate.TreatmentId = treatment.Id;
        var createdBill = await service.AddBillAsync(billToCreate);
        Assert.Equal(patient.Id, createdBill.PatientId);
        Assert.Equal(treatment.Id, createdBill.TreatmentId);

        var mismatchedBill = ValidBill(otherPatient.Id);
        mismatchedBill.TreatmentId = treatment.Id;
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AddBillAsync(mismatchedBill));

        var billToUpdate = ValidBill(patient.Id);
        billToUpdate.Id = createdBill.Id;
        billToUpdate.PaidAmount = 25;
        billToUpdate.Status = "Partial";
        var updatedBill = await service.UpdateBillAsync(billToUpdate);
        Assert.Equal(25, updatedBill.PaidAmount);
        Assert.Equal("Partial", updatedBill.Status);

        await service.DeleteBillAsync(createdBill.Id);
        Assert.Equal(2, await context.Bills.CountAsync());
    }

    [Fact]
    public async Task RoomService_AllowsAdminToReadAndManageRooms()
    {
        await using var context = CreateContext();
        var patient = CreatePatient(1, assignedDoctorId: 42);
        context.Users.Add(CreateDoctor(42));
        context.Patients.Add(patient);
        context.Rooms.AddRange(
            CreateRoom(1, "101", "General", "Available"),
            CreateRoom(2, "201", "ICU", "Occupied"));
        await context.SaveChangesAsync();
        var service = new RoomService(
            new RoomRepository(context),
            new PatientRepository(context),
            new FakeCurrentUserContext(new CurrentUser(1, "Admin")));

        Assert.Equal(2, (await service.GetAllRoomsAsync()).Count);
        Assert.Single(await service.GetRoomsByTypeAsync("ICU"));
        Assert.Single(await service.GetAvailableRoomsAsync());
        Assert.Equal("101", (await service.GetRoomByIdAsync(1))?.RoomNumber);

        var newRoom = ValidRoom("301");
        newRoom.CurrentPatientId = patient.Id;
        var created = await service.AddRoomAsync(newRoom);
        Assert.Equal(patient.Id, created.CurrentPatientId);
        Assert.Equal("301", created.RoomNumber);

        var update = ValidRoom("302");
        update.Id = created.Id;
        update.Status = "Maintenance";
        var updated = await service.UpdateRoomAsync(update);
        Assert.Equal("302", updated.RoomNumber);
        Assert.Equal("Maintenance", updated.Status);

        var invalidUpdate = ValidRoom("303");
        invalidUpdate.Id = created.Id;
        invalidUpdate.Capacity = 1;
        invalidUpdate.CurrentOccupancy = 2;
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateRoomAsync(invalidUpdate));

        await service.DeleteRoomAsync(created.Id);
        Assert.Equal(2, await context.Rooms.CountAsync());
    }

    [Theory]
    [InlineData("Doctor", 42)]
    [InlineData("Nurse", 99)]
    public async Task NonAdmin_CannotReadOrManageRooms(string role, int userId)
    {
        await using var context = CreateContext();
        context.Rooms.Add(CreateRoom(1, "101", "General", "Available"));
        await context.SaveChangesAsync();
        var service = new RoomService(
            new RoomRepository(context),
            new PatientRepository(context),
            new FakeCurrentUserContext(new CurrentUser(userId, role)));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetAllRoomsAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetRoomByIdAsync(1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetRoomsByTypeAsync("General"));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetAvailableRoomsAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.AddRoomAsync(new RoomDto()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateRoomAsync(new RoomDto { Id = 1 }));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.DeleteRoomAsync(1));
        Assert.Single(await context.Rooms.ToListAsync());
    }

    [Fact]
    public async Task EquipmentService_AdminCanReadFilterCreateUpdateAndDelete()
    {
        await using var context = CreateContext();
        context.Equipment.AddRange(
            CreateEquipment(1, "ECG001", "Diagnostic", "Available"),
            CreateEquipment(2, "VEN001", "Monitoring", "Maintenance"));
        await context.SaveChangesAsync();
        var service = new EquipmentService(
            new EquipmentRepository(context),
            new FakeCurrentUserContext(new CurrentUser(1, "Admin")));

        Assert.Equal(2, (await service.GetAllEquipmentAsync()).Count);
        Assert.Single(await service.GetEquipmentByStatusAsync("Available"));
        Assert.Single(await service.GetEquipmentByCategoryAsync("Diagnostic"));
        Assert.Equal("ECG Machine", (await service.GetEquipmentByIdAsync(1))?.EquipmentName);

        var created = await service.AddEquipmentAsync(ValidEquipment("XR001"));
        Assert.Equal("XR001", created.EquipmentCode);
        Assert.Equal(3, await context.Equipment.CountAsync());

        var update = ValidEquipment("XR002");
        update.Id = created.Id;
        update.Status = "In Use";
        var updated = await service.UpdateEquipmentAsync(update);
        Assert.Equal("XR002", updated.EquipmentCode);
        Assert.Equal("In Use", updated.Status);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetEquipmentByStatusAsync("Unknown"));
        var invalidQuantities = ValidEquipment("INVALID");
        invalidQuantities.AvailableQuantity = 5;
        invalidQuantities.TotalQuantity = 3;
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.AddEquipmentAsync(invalidQuantities));

        await service.DeleteEquipmentAsync(created.Id);
        Assert.Equal(2, await context.Equipment.CountAsync());
    }

    [Theory]
    [InlineData("Doctor", 42)]
    [InlineData("Nurse", 99)]
    public async Task NonAdmin_CannotReadOrManageEquipment(string role, int userId)
    {
        await using var context = CreateContext();
        context.Equipment.Add(CreateEquipment(1, "ECG001", "Diagnostic", "Available"));
        await context.SaveChangesAsync();
        var service = new EquipmentService(
            new EquipmentRepository(context),
            new FakeCurrentUserContext(new CurrentUser(userId, role)));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetAllEquipmentAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetEquipmentByIdAsync(1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetEquipmentByStatusAsync("Available"));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetEquipmentByCategoryAsync("Diagnostic"));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.AddEquipmentAsync(new EquipmentDto()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateEquipmentAsync(new EquipmentDto { Id = 1 }));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.DeleteEquipmentAsync(1));
        Assert.Single(await context.Equipment.ToListAsync());
    }

    [Fact]
    public async Task TreatmentService_ScopesDoctorReadsAndBindsNewTreatmentToAssignedDoctor()
    {
        await using var context = CreateContext();
        var assignedPatient = CreatePatient(1, assignedDoctorId: 42);
        var otherPatient = CreatePatient(2, assignedDoctorId: 77);
        var doctor = CreateDoctor(42);
        var otherDoctor = CreateDoctor(77);
        context.Patients.AddRange(assignedPatient, otherPatient);
        context.Users.AddRange(doctor, otherDoctor);
        context.Treatments.AddRange(
            CreateTreatment(1, assignedPatient, doctor),
            CreateTreatment(2, otherPatient, otherDoctor));
        await context.SaveChangesAsync();
        var service = new TreatmentService(
            new TreatmentRepository(context),
            new PatientRepository(context),
            new FakeCurrentUserContext(new CurrentUser(42, "Doctor")));

        var treatments = await service.GetAllTreatmentsAsync();
        Assert.Equal(new[] { 1 }, treatments.Select(treatment => treatment.PatientId));
        Assert.Equal(new[] { 1 }, (await service.GetTreatmentsByDoctorAsync(77))
            .Select(treatment => treatment.PatientId));
        Assert.Null(await service.GetTreatmentByIdAsync(2));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GetTreatmentsByPatientAsync(2));

        await service.AddTreatmentAsync(new TreatmentDto
        {
            PatientId = 1,
            DoctorId = 77,
            TreatmentName = "Care plan",
            Description = "Assigned patient treatment",
            StartDate = DateTime.UtcNow.Date,
            Status = "Ongoing"
        });
        var addedTreatment = await context.Treatments
            .OrderBy(treatment => treatment.Id)
            .LastAsync();
        Assert.Equal(42, addedTreatment.DoctorId);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.AddTreatmentAsync(new TreatmentDto
            {
                PatientId = 2,
                DoctorId = 42,
                TreatmentName = "Out of scope",
                Description = string.Empty,
                StartDate = DateTime.UtcNow.Date,
                Status = "Ongoing"
            }));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.UpdateTreatmentAsync(new TreatmentDto
            {
                Id = 1,
                PatientId = 2,
                DoctorId = 77,
                TreatmentName = "Move to another patient",
                Description = string.Empty,
                StartDate = DateTime.UtcNow.Date,
                Status = "Ongoing"
            }));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.DeleteTreatmentAsync(1));

        var updatedTreatment = await service.UpdateTreatmentAsync(new TreatmentDto
        {
            Id = 1,
            PatientId = 1,
            DoctorId = 77,
            TreatmentName = "Updated care plan",
            Description = "Updated by assigned doctor",
            StartDate = DateTime.UtcNow.Date,
            Status = "Completed"
        });
        Assert.Equal(42, updatedTreatment.DoctorId);
        Assert.Equal("Updated care plan", updatedTreatment.TreatmentName);
    }

    [Fact]
    public async Task TreatmentService_AllowsAdminAndDeniesNurseUntilAssignmentExists()
    {
        await using var context = CreateContext();
        var patient = CreatePatient(1, assignedDoctorId: 42);
        var doctor = CreateDoctor(42);
        context.Patients.Add(patient);
        context.Users.Add(doctor);
        context.Treatments.Add(CreateTreatment(1, patient, doctor));
        await context.SaveChangesAsync();

        var repository = new TreatmentRepository(context);
        var patientStore = new PatientRepository(context);
        var nurseService = new TreatmentService(
            repository,
            patientStore,
            new FakeCurrentUserContext(new CurrentUser(99, "Nurse")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.GetAllTreatmentsAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.GetTreatmentsByPatientAsync(1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.AddTreatmentAsync(new TreatmentDto()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            nurseService.DeleteTreatmentAsync(1));

        var adminService = new TreatmentService(
            repository,
            patientStore,
            new FakeCurrentUserContext(new CurrentUser(1, "Admin")));
        Assert.Single(await adminService.GetAllTreatmentsAsync());
        var added = await adminService.AddTreatmentAsync(new TreatmentDto
        {
            PatientId = 1,
            TreatmentName = "Admin-created plan",
            Description = "Admin access",
            StartDate = DateTime.UtcNow.Date,
            Status = "Ongoing"
        });
        Assert.Equal(42, added.DoctorId);
        await adminService.DeleteTreatmentAsync(added.Id);
        Assert.Single(await context.Treatments.ToListAsync());
    }

    [Fact]
    public async Task ReportService_ScopesDoctorReadsAndDeniesDoctorWrites()
    {
        await using var context = CreateContext();
        var assignedPatient = CreatePatient(1, assignedDoctorId: 42);
        var otherPatient = CreatePatient(2, assignedDoctorId: 77);
        var doctor = CreateDoctor(42);
        var otherDoctor = CreateDoctor(77);
        context.Patients.AddRange(assignedPatient, otherPatient);
        context.Users.AddRange(doctor, otherDoctor);
        context.Reports.AddRange(
            CreateReport(1, assignedPatient, doctor, "Lab"),
            CreateReport(2, otherPatient, otherDoctor, "Imaging"));
        await context.SaveChangesAsync();

        var repository = new ReportRepository(context);
        var patientStore = new PatientRepository(context);
        var doctorService = new ReportService(
            repository,
            patientStore,
            new FakeCurrentUserContext(new CurrentUser(42, "Doctor")));

        Assert.Equal(new[] { 1 }, (await doctorService.GetAllReportsAsync()).Select(report => report.Id));
        Assert.NotNull(await doctorService.GetReportByIdAsync(1));
        Assert.Null(await doctorService.GetReportByIdAsync(2));
        Assert.Single(await doctorService.GetReportsByPatientAsync(1));
        Assert.Single(await doctorService.GetReportsByDoctorAsync(77));
        Assert.Single(await doctorService.GetReportsByTypeAsync("Lab"));
        Assert.Empty(await doctorService.GetReportsByTypeAsync("Imaging"));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.GetReportsByPatientAsync(2));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.AddReportAsync(ValidReport(1, 42)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.UpdateReportAsync(ValidReport(1, 42)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            doctorService.DeleteReportAsync(1));
        Assert.Equal(2, await context.Reports.CountAsync());
    }

    [Fact]
    public async Task ReportService_AllowsAdminCrudAndDeniesNurseAccess()
    {
        await using var context = CreateContext();
        var patient = CreatePatient(1, assignedDoctorId: 42);
        var otherPatient = CreatePatient(2, assignedDoctorId: 77);
        var doctor = CreateDoctor(42);
        var otherDoctor = CreateDoctor(77);
        context.Patients.AddRange(patient, otherPatient);
        context.Users.AddRange(doctor, otherDoctor);
        context.Reports.AddRange(
            CreateReport(1, patient, doctor, "Lab"),
            CreateReport(2, otherPatient, otherDoctor, "Imaging"));
        await context.SaveChangesAsync();

        var repository = new ReportRepository(context);
        var patientStore = new PatientRepository(context);
        var nurseService = new ReportService(
            repository,
            patientStore,
            new FakeCurrentUserContext(new CurrentUser(99, "Nurse")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => nurseService.GetAllReportsAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => nurseService.GetReportByIdAsync(1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => nurseService.GetReportsByPatientAsync(1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => nurseService.GetReportsByDoctorAsync(42));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => nurseService.GetReportsByTypeAsync("Lab"));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => nurseService.AddReportAsync(new ReportDto()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => nurseService.UpdateReportAsync(new ReportDto()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => nurseService.DeleteReportAsync(1));

        var adminService = new ReportService(
            repository,
            patientStore,
            new FakeCurrentUserContext(new CurrentUser(1, "Admin")));
        Assert.Equal(2, (await adminService.GetAllReportsAsync()).Count);
        Assert.NotNull(await adminService.GetReportByIdAsync(2));
        Assert.Single(await adminService.GetReportsByPatientAsync(2));
        Assert.Single(await adminService.GetReportsByDoctorAsync(77));
        Assert.Single(await adminService.GetReportsByTypeAsync("Lab"));

        var created = await adminService.AddReportAsync(ValidReport(1, 42));
        Assert.Equal("New report", created.ReportTitle);
        created.ReportTitle = "Updated report";
        var updated = await adminService.UpdateReportAsync(created);
        Assert.Equal("Updated report", updated.ReportTitle);
        await adminService.DeleteReportAsync(created.Id);
        Assert.Equal(2, await context.Reports.CountAsync());
    }

    private static HealthNexusDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<HealthNexusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new HealthNexusDbContext(options);
    }

    private static Patient CreatePatient(int id, int assignedDoctorId) => new()
    {
        Id = id,
        FullName = $"Patient {id}",
        Email = $"patient{id}@example.com",
        ContactNumber = $"555-000{id}",
        Address = "Test address",
        Gender = "Other",
        MedicalHistory = string.Empty,
        DateOfBirth = new DateTime(1990, 1, 1),
        AssignedDoctorId = assignedDoctorId
    };

    private static MedicalRecord CreateMedicalRecord(int id, Patient patient, User doctor) => new()
    {
        Id = id,
        Patient = patient,
        PatientId = patient.Id,
        Doctor = doctor,
        DoctorId = doctor.Id,
        RecordDate = DateTime.UtcNow,
        Diagnosis = "Test diagnosis",
        Treatment = "Test treatment",
        Notes = string.Empty,
        Status = "Active",
        CreatedAt = DateTime.UtcNow
    };

    private static User CreateDoctor(int id) => new()
    {
        Id = id,
        FullName = $"Doctor {id}",
        Email = $"doctor{id}@example.com",
        PasswordHash = "hash",
        RoleId = 2
    };

    private static Appointment CreateAppointment(int id, Patient patient, User doctor) => new()
    {
        Id = id,
        Patient = patient,
        PatientId = patient.Id,
        Doctor = doctor,
        DoctorId = doctor.Id,
        AppointmentDate = DateTime.UtcNow.AddDays(1),
        Duration = TimeSpan.FromMinutes(30),
        Status = "Scheduled",
        Reason = "Checkup",
        Notes = string.Empty
    };

    private static Report CreateReport(int id, Patient patient, User doctor, string reportType) => new()
    {
        Id = id,
        Patient = patient,
        PatientId = patient.Id,
        Doctor = doctor,
        DoctorId = doctor.Id,
        ReportType = reportType,
        ReportTitle = $"{reportType} report",
        Content = "Test content",
        ReportDate = DateTime.UtcNow,
        Status = "Pending",
        FileUrl = string.Empty,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    private static ReportDto ValidReport(int patientId, int doctorId) => new()
    {
        PatientId = patientId,
        DoctorId = doctorId,
        ReportType = "Lab",
        ReportTitle = "New report",
        Content = "Test content",
        ReportDate = DateTime.UtcNow,
        Status = "Pending",
        FileUrl = string.Empty
    };

    private static Treatment CreateTreatment(int id, Patient patient, User doctor) => new()
    {
        Id = id,
        Patient = patient,
        PatientId = patient.Id,
        Doctor = doctor,
        DoctorId = doctor.Id,
        TreatmentName = $"Treatment {id}",
        Description = string.Empty,
        StartDate = DateTime.UtcNow.Date,
        Status = "Ongoing"
    };

    private static Bill CreateBill(int id, Patient patient, string billNumber) => new()
    {
        Id = id,
        Patient = patient,
        PatientId = patient.Id,
        BillNumber = billNumber,
        IssueDate = DateTime.UtcNow.Date,
        DueDate = DateTime.UtcNow.Date.AddDays(30),
        TotalAmount = 100,
        PaidAmount = 0,
        Status = "Pending",
        Description = string.Empty,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    private static BillDto ValidBill(int patientId) => new()
    {
        PatientId = patientId,
        BillNumber = $"BILL-{Guid.NewGuid():N}"[..13],
        IssueDate = DateTime.UtcNow.Date,
        DueDate = DateTime.UtcNow.Date.AddDays(30),
        TotalAmount = 100,
        PaidAmount = 0,
        Status = "Pending",
        Description = "Test bill"
    };

    private static Room CreateRoom(int id, string roomNumber, string roomType, string status) => new()
    {
        Id = id,
        RoomNumber = roomNumber,
        RoomType = roomType,
        Capacity = 2,
        CurrentOccupancy = status == "Occupied" ? 1 : 0,
        Status = status,
        DailyRate = 100,
        Facilities = "Basic amenities",
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    private static RoomDto ValidRoom(string roomNumber) => new()
    {
        RoomNumber = roomNumber,
        RoomType = "General",
        Capacity = 2,
        CurrentOccupancy = 0,
        Status = "Available",
        DailyRate = 100,
        Facilities = "Basic amenities"
    };

    private static Equipment CreateEquipment(int id, string code, string category, string status) => new()
    {
        Id = id,
        EquipmentName = code == "ECG001" ? "ECG Machine" : "Ventilator",
        EquipmentCode = code,
        Category = category,
        Status = status,
        PurchaseDate = new DateTime(2023, 1, 1),
        MaintenanceDate = new DateTime(2024, 1, 1),
        Location = "Clinical storage",
        AvailableQuantity = 2,
        TotalQuantity = 3,
        ManufacturerName = "Existing manufacturer",
        Specifications = "Existing specifications",
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    private static EquipmentDto ValidEquipment(string code) => new()
    {
        EquipmentName = "Test equipment",
        EquipmentCode = code,
        Category = "Diagnostic",
        Status = "Available",
        PurchaseDate = new DateTime(2023, 1, 1),
        MaintenanceDate = new DateTime(2024, 1, 1),
        Location = "Clinical storage",
        AvailableQuantity = 2,
        TotalQuantity = 3,
        ManufacturerName = "Test manufacturer",
        Specifications = "Test specifications"
    };

    private sealed class FakeCurrentUserContext : ICurrentUserContext
    {
        private readonly CurrentUser _user;

        public FakeCurrentUserContext(CurrentUser user)
        {
            _user = user;
        }

        public Task<CurrentUser> GetCurrentUserAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_user);
        }
    }
}
