namespace HealthNexus.ApplicationLayer.Patients.DTOs;

public sealed record PatientResultDto
{
    public int Id { get; init; }
    public required string FullName { get; init; }
    public DateTime DateOfBirth { get; init; }
    public required string Gender { get; init; }
    public required string ContactNumber { get; init; }
    public required string Address { get; init; }
    public string? MedicalHistory { get; init; }
    public int AssignedDoctorId { get; init; }
    public string? AssignedDoctorName { get; init; }
}
