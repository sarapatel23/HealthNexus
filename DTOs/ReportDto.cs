using System.ComponentModel.DataAnnotations;

namespace HealthNexus.DTOs
{
    public class ReportDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Patient ID is required")]
        public int PatientId { get; set; }

        public string PatientName { get; set; }

        [Required(ErrorMessage = "Doctor ID is required")]
        public int DoctorId { get; set; }

        public string DoctorName { get; set; }

        [Required(ErrorMessage = "Report type is required")]
        [StringLength(50, ErrorMessage = "Report type cannot exceed 50 characters")]
        public string ReportType { get; set; }

        [Required(ErrorMessage = "Report title is required")]
        [StringLength(200, ErrorMessage = "Report title cannot exceed 200 characters")]
        public string ReportTitle { get; set; }

        [Required(ErrorMessage = "Content is required")]
        [StringLength(5000, ErrorMessage = "Content cannot exceed 5000 characters")]
        public string Content { get; set; }

        [Required(ErrorMessage = "Report date is required")]
        public DateTime ReportDate { get; set; }

        [Required(ErrorMessage = "Status is required")]
        [RegularExpression(@"^(Pending|Reviewed|Finalized)$", ErrorMessage = "Status must be Pending, Reviewed, or Finalized")]
        public string Status { get; set; }

        [StringLength(500, ErrorMessage = "File URL cannot exceed 500 characters")]
        public string FileUrl { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
