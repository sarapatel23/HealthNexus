using System.ComponentModel.DataAnnotations;

namespace HealthNexus.DTOs
{
    public class EquipmentDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Equipment name is required")]
        [StringLength(100, ErrorMessage = "Equipment name cannot exceed 100 characters")]
        public string EquipmentName { get; set; }

        [Required(ErrorMessage = "Equipment code is required")]
        [StringLength(50, ErrorMessage = "Equipment code cannot exceed 50 characters")]
        public string EquipmentCode { get; set; }

        [Required(ErrorMessage = "Category is required")]
        [StringLength(50, ErrorMessage = "Category cannot exceed 50 characters")]
        public string Category { get; set; }

        [Required(ErrorMessage = "Status is required")]
        [RegularExpression(@"^(Available|In Use|Maintenance|Inactive)$", ErrorMessage = "Status must be Available, In Use, Maintenance, or Inactive")]
        public string Status { get; set; }

        [Required(ErrorMessage = "Purchase date is required")]
        public DateTime PurchaseDate { get; set; }

        public DateTime? MaintenanceDate { get; set; }

        [StringLength(100, ErrorMessage = "Location cannot exceed 100 characters")]
        public string Location { get; set; }

        [Range(0, 1000, ErrorMessage = "Available quantity must be between 0 and 1000")]
        public int AvailableQuantity { get; set; }

        [Range(1, 1000, ErrorMessage = "Total quantity must be between 1 and 1000")]
        public int TotalQuantity { get; set; }

        [StringLength(100, ErrorMessage = "Manufacturer name cannot exceed 100 characters")]
        public string ManufacturerName { get; set; }

        [StringLength(500, ErrorMessage = "Specifications cannot exceed 500 characters")]
        public string Specifications { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
