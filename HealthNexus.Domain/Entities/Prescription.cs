namespace HealthNexus.Models
{
    public class Prescription
    {
        public int Id { get; set; }
        public int MedicalRecordId { get; set; }
        public MedicalRecord MedicalRecord { get; set; }
        public string MedicineName { get; set; }
        public string Dosage { get; set; }
        public string Frequency { get; set; } // e.g., "3 times a day"
        public int DurationDays { get; set; }
        public string Instructions { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
