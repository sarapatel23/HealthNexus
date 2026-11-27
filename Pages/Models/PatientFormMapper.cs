using HealthNexus.ApplicationLayer.Patients.Commands;

namespace HealthNexus.Pages.Models;

public static class PatientFormMapper
{
    public static CreatePatientCommand ToCreateCommand(PatientFormModel form)
    {
        ArgumentNullException.ThrowIfNull(form);

        return new CreatePatientCommand
        {
            FullName = form.FullName,
            DateOfBirth = form.DateOfBirth,
            Gender = form.Gender,
            ContactNumber = form.ContactNumber,
            Address = form.Address,
            MedicalHistory = form.MedicalHistory,
            AssignedDoctorId = form.AssignedDoctorId
        };
    }
}
