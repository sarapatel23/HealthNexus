namespace HealthNexus.ApplicationLayer.Patients.DTOs;

public sealed record DeletePatientResultDto
{
    public int PatientId { get; init; }
    public bool Deleted { get; init; }
}
