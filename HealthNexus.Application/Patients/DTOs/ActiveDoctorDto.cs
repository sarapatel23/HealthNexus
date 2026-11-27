namespace HealthNexus.ApplicationLayer.Patients.DTOs;

public sealed record ActiveDoctorDto
{
    public int Id { get; init; }
    public required string FullName { get; init; }
}
