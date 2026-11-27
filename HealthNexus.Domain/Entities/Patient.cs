namespace HealthNexus.Models;

public class Patient : HealthNexus.Domain.Entities.IDomainEntity
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string BloodGroup { get; set; } = string.Empty;
    public string EmergencyContact { get; set; } = string.Empty;
    public string EmergencyContactNumber { get; set; } = string.Empty;
    public string MedicalHistory { get; set; } = string.Empty;
    public string Allergies { get; set; } = string.Empty;
    public string CurrentMedications { get; set; } = string.Empty;
    public bool IsLowIncome { get; set; }
    public int AssignedDoctorId { get; set; }
    public User? AssignedDoctor { get; set; }
    public int? RoomId { get; set; }
    public Room? Room { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Treatment> Treatments { get; set; } = new List<Treatment>();
    public ICollection<Bill> Bills { get; set; } = new List<Bill>();
    public ICollection<Report> Reports { get; set; } = new List<Report>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public static Patient Create(
        string fullName,
        DateTime dateOfBirth,
        string gender,
        string contactNumber,
        string address,
        int assignedDoctorId,
        string? medicalHistory = null)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("Patient name is required.", nameof(fullName));
        }

        if (dateOfBirth.Date > DateTime.UtcNow.Date)
        {
            throw new ArgumentException("Date of birth cannot be in the future.", nameof(dateOfBirth));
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

        return new Patient
        {
            FullName = fullName.Trim(),
            DateOfBirth = dateOfBirth.Date,
            Gender = gender.Trim(),
            ContactNumber = contactNumber.Trim(),
            Address = address.Trim(),
            MedicalHistory = medicalHistory?.Trim() ?? string.Empty,
            AssignedDoctorId = assignedDoctorId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void UpdateDetails(
        string fullName,
        DateTime dateOfBirth,
        string gender,
        string contactNumber,
        string address,
        int assignedDoctorId,
        string? medicalHistory = null)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("Patient name is required.", nameof(fullName));
        }

        if (dateOfBirth.Date > DateTime.UtcNow.Date)
        {
            throw new ArgumentException("Date of birth cannot be in the future.", nameof(dateOfBirth));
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

        FullName = fullName.Trim();
        DateOfBirth = dateOfBirth.Date;
        Gender = gender.Trim();
        ContactNumber = contactNumber.Trim();
        Address = address.Trim();
        MedicalHistory = medicalHistory?.Trim() ?? string.Empty;
        AssignedDoctorId = assignedDoctorId;
        UpdatedAt = DateTime.UtcNow;
    }
}
