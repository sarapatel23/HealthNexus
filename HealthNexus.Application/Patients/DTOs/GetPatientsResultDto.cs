namespace HealthNexus.ApplicationLayer.Patients.DTOs;

public sealed record GetPatientsResultDto
{
    public required IReadOnlyList<PatientResultDto> Patients { get; init; }
    public int TotalCount { get; init; }
    public int PageNumber { get; init; }
    public int PageSize { get; init; }

    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
