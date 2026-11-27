using HealthNexus.ApplicationLayer.Patients.DTOs;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Patients.Handlers;

internal static class PatientResultMapper
{
    public static PatientResultDto Map(Patient patient)
    {
        return new PatientResultDto
        {
            Id = patient.Id,
            FullName = patient.FullName,
            DateOfBirth = patient.DateOfBirth,
            Gender = patient.Gender,
            ContactNumber = patient.ContactNumber,
            Address = patient.Address,
            MedicalHistory = patient.MedicalHistory,
            AssignedDoctorId = patient.AssignedDoctorId,
            AssignedDoctorName = patient.AssignedDoctor?.FullName
        };
    }

}
