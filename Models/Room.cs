namespace HealthNexus.Models
{
    public class Room
    {
        public int Id { get; set; }
        public string RoomNumber { get; set; }
        public string RoomType { get; set; } // General Ward, ICU, Private, Semi-Private
        public int Capacity { get; set; }
        public int CurrentOccupancy { get; set; }
        public string Status { get; set; } // Available, Occupied, Maintenance
        public decimal DailyRate { get; set; }
        public string Facilities { get; set; } // Comma-separated
        public int? CurrentPatientId { get; set; }
        public Patient CurrentPatient { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
