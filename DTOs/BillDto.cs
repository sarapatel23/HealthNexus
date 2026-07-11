using System.ComponentModel.DataAnnotations;

namespace HealthNexus.DTOs
{
    public class BillDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Patient ID is required")]
        public int PatientId { get; set; }

        public string PatientName { get; set; }

        public int? TreatmentId { get; set; }

        [Required(ErrorMessage = "Bill number is required")]
        [StringLength(50, ErrorMessage = "Bill number cannot exceed 50 characters")]
        public string BillNumber { get; set; }

        [Required(ErrorMessage = "Issue date is required")]
        public DateTime IssueDate { get; set; }

        [Required(ErrorMessage = "Due date is required")]
        public DateTime DueDate { get; set; }

        [Range(0.01, double.MaxValue, ErrorMessage = "Total amount must be greater than 0")]
        public decimal TotalAmount { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Paid amount must be positive")]
        public decimal PaidAmount { get; set; }

        public decimal RemainingAmount => TotalAmount - PaidAmount;

        [Required(ErrorMessage = "Status is required")]
        [RegularExpression(@"^(Pending|Partial|Paid|Overdue)$", ErrorMessage = "Status must be Pending, Partial, Paid, or Overdue")]
        public string Status { get; set; }

        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
        public string Description { get; set; }

        public bool IsLowCostApplied { get; set; }

        [Range(0, 100, ErrorMessage = "Discount percentage must be between 0 and 100")]
        public decimal DiscountPercentage { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
