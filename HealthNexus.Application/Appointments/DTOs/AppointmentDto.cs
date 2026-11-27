using System.ComponentModel.DataAnnotations;

namespace HealthNexus.ApplicationLayer.Appointments.DTOs;

public sealed class AppointmentDto
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Patient is required")]
    public int PatientId { get; set; }

    public string PatientName { get; set; } = string.Empty;
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;

    [Required]
    public DateTime AppointmentDate { get; set; }

    public TimeSpan Duration { get; set; }

    [Required]
    [RegularExpression(@"^(Scheduled|Completed|Cancelled|No-show)$")]
    public string Status { get; set; } = "Scheduled";

    [StringLength(200)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(500)]
    public string Notes { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
