using System.ComponentModel.DataAnnotations;

namespace HealthNexus.ApplicationLayer.Billing.DTOs;

public sealed class BillDto
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Patient is required")]
    public int PatientId { get; set; }

    public string PatientName { get; set; } = string.Empty;
    public int? TreatmentId { get; set; }

    [Required]
    [StringLength(50)]
    public string BillNumber { get; set; } = string.Empty;

    [Required]
    public DateTime IssueDate { get; set; }

    [Required]
    public DateTime DueDate { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal TotalAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal PaidAmount { get; set; }

    public decimal RemainingAmount => TotalAmount - PaidAmount;

    [Required]
    [RegularExpression(@"^(Pending|Partial|Paid|Overdue)$")]
    public string Status { get; set; } = "Pending";

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    public bool IsLowCostApplied { get; set; }

    [Range(0, 100)]
    public decimal DiscountPercentage { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
