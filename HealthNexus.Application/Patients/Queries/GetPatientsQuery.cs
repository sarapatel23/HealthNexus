namespace HealthNexus.ApplicationLayer.Patients.Queries;

public sealed record GetPatientsQuery(
    string? SearchTerm = null,
    int? AssignedDoctorId = null,
    int PageNumber = 1,
    int PageSize = 10);
