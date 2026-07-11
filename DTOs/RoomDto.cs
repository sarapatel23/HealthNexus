using System.ComponentModel.DataAnnotations;

namespace HealthNexus.DTOs
{
    public class RoomDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Room number is required")]
        [StringLength(20, ErrorMessage = "Room number cannot exceed 20 characters")]
        public string RoomNumber { get; set; }

        [Required(ErrorMessage = "Room type is required")]
        [StringLength(50, ErrorMessage = "Room type cannot exceed 50 characters")]
        public string RoomType { get; set; }

        [Range(1, 100, ErrorMessage = "Capacity must be between 1 and 100")]
        public int Capacity { get; set; }

        [Range(0, 100, ErrorMessage = "Current occupancy cannot exceed capacity")]
        public int CurrentOccupancy { get; set; }

        [Required(ErrorMessage = "Status is required")]
        [RegularExpression(@"^(Available|Occupied|Maintenance)$", ErrorMessage = "Status must be Available, Occupied, or Maintenance")]
        public string Status { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Daily rate must be positive")]
        public decimal DailyRate { get; set; }

        [StringLength(500, ErrorMessage = "Facilities cannot exceed 500 characters")]
        public string Facilities { get; set; }

        public int? CurrentPatientId { get; set; }

        public string CurrentPatientName { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
