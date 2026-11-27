using System.ComponentModel.DataAnnotations;

namespace HealthNexus.ApplicationLayer.Equipment.DTOs;

public sealed class EquipmentDto
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string EquipmentName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string EquipmentCode { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Category { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^(Available|In Use|Maintenance|Inactive)$")]
    public string Status { get; set; } = "Available";

    [Required]
    public DateTime PurchaseDate { get; set; }

    public DateTime? MaintenanceDate { get; set; }

    [StringLength(100)]
    public string Location { get; set; } = string.Empty;

    [Range(0, 1000)]
    public int AvailableQuantity { get; set; }

    [Range(1, 1000)]
    public int TotalQuantity { get; set; }

    [StringLength(100)]
    public string ManufacturerName { get; set; } = string.Empty;

    [StringLength(500)]
    public string Specifications { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
