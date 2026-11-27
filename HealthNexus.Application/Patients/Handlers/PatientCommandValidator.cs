using HealthNexus.ApplicationLayer.Patients.Commands;

namespace HealthNexus.ApplicationLayer.Patients.Handlers;

internal static class PatientCommandValidator
{
    public static void Validate(CreatePatientCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        ValidatePatientFields(
            command.FullName,
            command.DateOfBirth,
            command.Gender,
            command.ContactNumber,
            command.Address,
            command.AssignedDoctorId);
    }

    public static void Validate(UpdatePatientCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.Id <= 0)
        {
            throw new ArgumentException("A valid patient ID is required.", nameof(command.Id));
        }

        ValidatePatientFields(
            command.FullName,
            command.DateOfBirth,
            command.Gender,
            command.ContactNumber,
            command.Address,
            command.AssignedDoctorId);
    }

    public static void Validate(DeletePatientCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.PatientId <= 0)
        {
            throw new ArgumentException("A valid patient ID is required.", nameof(command.PatientId));
        }
    }

    private static void ValidatePatientFields(
        string fullName,
        DateTime dateOfBirth,
        string gender,
        string contactNumber,
        string address,
        int assignedDoctorId)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("Patient name is required.", nameof(fullName));
        }

        if (dateOfBirth == default)
        {
            throw new ArgumentException("Patient date of birth is required.", nameof(dateOfBirth));
        }

        if (string.IsNullOrWhiteSpace(gender))
        {
            throw new ArgumentException("Patient gender is required.", nameof(gender));
        }

        if (string.IsNullOrWhiteSpace(contactNumber))
        {
            throw new ArgumentException("Patient contact number is required.", nameof(contactNumber));
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            throw new ArgumentException("Patient address is required.", nameof(address));
        }

        if (assignedDoctorId <= 0)
        {
            throw new ArgumentException("A valid assigned doctor is required.", nameof(assignedDoctorId));
        }
    }
}
