using System.ComponentModel.DataAnnotations;

namespace HealthNexus.DTOs
{
    public class AppointmentDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Patient ID is required")]
        public int PatientId { get; set; }

        public string PatientName { get; set; }

        [Required(ErrorMessage = "Doctor ID is required")]
        public int DoctorId { get; set; }

        public string DoctorName { get; set; }

        [Required(ErrorMessage = "Appointment date is required")]
        public DateTime AppointmentDate { get; set; }

        [Required(ErrorMessage = "Duration is required")]
        public TimeSpan Duration { get; set; }

        [Required(ErrorMessage = "Status is required")]
        [RegularExpression(@"^(Scheduled|Completed|Cancelled|No-show)$", ErrorMessage = "Status must be Scheduled, Completed, Cancelled, or No-show")]
        public string Status { get; set; }

        [StringLength(200, ErrorMessage = "Reason cannot exceed 200 characters")]
        public string Reason { get; set; }

        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        public string Notes { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
