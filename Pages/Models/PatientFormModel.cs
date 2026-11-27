using System.ComponentModel.DataAnnotations;

namespace HealthNexus.Pages.Models;

public sealed class PatientFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Full name is required")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Date of birth is required")]
    public DateTime DateOfBirth { get; set; }

    [Required(ErrorMessage = "Gender is required")]
    public string Gender { get; set; } = string.Empty;

    [Required(ErrorMessage = "Contact number is required")]
    public string ContactNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required")]
    public string Address { get; set; } = string.Empty;

    public string MedicalHistory { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Please assign a doctor")]
    public int AssignedDoctorId { get; set; }
}
