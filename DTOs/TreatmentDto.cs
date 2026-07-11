using System.ComponentModel.DataAnnotations;

namespace HealthNexus.DTOs
{
    public class TreatmentDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Patient ID is required")]
        public int PatientId { get; set; }

        public string PatientName { get; set; }

        [Required(ErrorMessage = "Doctor ID is required")]
        public int DoctorId { get; set; }

        public string DoctorName { get; set; }

        [Required(ErrorMessage = "Treatment name is required")]
        [StringLength(100, ErrorMessage = "Treatment name cannot exceed 100 characters")]
        public string TreatmentName { get; set; }

        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Start date is required")]
        public DateTime StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        [Required(ErrorMessage = "Status is required")]
        [RegularExpression(@"^(Ongoing|Completed|On Hold)$", ErrorMessage = "Status must be Ongoing, Completed, or On Hold")]
        public string Status { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Total cost must be positive")]
        public decimal TotalCost { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Paid amount must be positive")]
        public decimal PaidAmount { get; set; }

        public decimal RemainingBalance => TotalCost - PaidAmount;

        public bool IsLowCostSupport { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
