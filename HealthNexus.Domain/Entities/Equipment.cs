namespace HealthNexus.Models
{
    public class Equipment
    {
        public int Id { get; set; }
        public string EquipmentName { get; set; }
        public string EquipmentCode { get; set; }
        public string Category { get; set; } // Diagnostic, Monitoring, Surgical, etc.
        public string Status { get; set; } // Available, In Use, Maintenance, Inactive
        public DateTime PurchaseDate { get; set; }
        public DateTime? MaintenanceDate { get; set; }
        public string Location { get; set; }
        public int AvailableQuantity { get; set; }
        public int TotalQuantity { get; set; }
        public string ManufacturerName { get; set; }
        public string Specifications { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
