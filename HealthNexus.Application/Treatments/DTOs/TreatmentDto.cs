using System.ComponentModel.DataAnnotations;

namespace HealthNexus.ApplicationLayer.Treatments.DTOs;

public sealed class TreatmentDto
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Patient is required")]
    public int PatientId { get; set; }

    public string PatientName { get; set; } = string.Empty;
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Treatment name is required")]
    [StringLength(100)]
    public string TreatmentName { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    [Required]
    [RegularExpression(@"^(Ongoing|Completed|On Hold)$")]
    public string Status { get; set; } = "Ongoing";

    [Range(0, double.MaxValue)]
    public decimal TotalCost { get; set; }

    [Range(0, double.MaxValue)]
    public decimal PaidAmount { get; set; }

    public decimal RemainingBalance => TotalCost - PaidAmount;
    public bool IsLowCostSupport { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
