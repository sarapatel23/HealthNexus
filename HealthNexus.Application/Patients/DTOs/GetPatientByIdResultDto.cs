namespace HealthNexus.ApplicationLayer.Patients.DTOs;

public sealed record GetPatientByIdResultDto
{
    public PatientResultDto? Patient { get; init; }
}
