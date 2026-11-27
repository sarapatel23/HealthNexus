using System.ComponentModel.DataAnnotations;

namespace HealthNexus.ApplicationLayer.Rooms.DTOs;

public sealed class RoomDto
{
    public int Id { get; set; }

    [Required]
    [StringLength(20)]
    public string RoomNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string RoomType { get; set; } = string.Empty;

    [Range(1, 100)]
    public int Capacity { get; set; }

    [Range(0, 100)]
    public int CurrentOccupancy { get; set; }

    [Required]
    [RegularExpression(@"^(Available|Occupied|Maintenance)$")]
    public string Status { get; set; } = "Available";

    [Range(0, double.MaxValue)]
    public decimal DailyRate { get; set; }

    [StringLength(500)]
    public string Facilities { get; set; } = string.Empty;

    public int? CurrentPatientId { get; set; }
    public string? CurrentPatientName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
