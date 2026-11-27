using System.ComponentModel.DataAnnotations;

namespace HealthNexus.ApplicationLayer.Reports.DTOs;

public sealed class ReportDto
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int PatientId { get; set; }

    public string PatientName { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int DoctorId { get; set; }

    public string DoctorName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string ReportType { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string ReportTitle { get; set; } = string.Empty;

    [Required]
    [StringLength(5000)]
    public string Content { get; set; } = string.Empty;

    [Required]
    public DateTime ReportDate { get; set; }

    [Required]
    [RegularExpression(@"^(Pending|Reviewed|Finalized)$")]
    public string Status { get; set; } = "Pending";

    [StringLength(500)]
    public string FileUrl { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
