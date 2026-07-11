    namespace HealthNexus.Models
    {
        public class Patient
        {
            public int Id { get; set; }
            public string FullName { get; set; }
            public DateTime DateOfBirth { get; set; }
            public string Gender { get; set; }
            public string ContactNumber { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string ZipCode { get; set; }
        public string BloodGroup { get; set; }
        public string EmergencyContact { get; set; }
        public string EmergencyContactNumber { get; set; }
        public string MedicalHistory { get; set; }
        public string Allergies { get; set; }
        public string CurrentMedications { get; set; }
        public bool IsLowIncome { get; set; }
        public int AssignedDoctorId { get; set; }
        public User AssignedDoctor { get; set; }
        public int? RoomId { get; set; }
        public Room Room { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public ICollection<Treatment> Treatments { get; set; }
        public ICollection<Bill> Bills { get; set; }
        public ICollection<Report> Reports { get; set; }
        public ICollection<Appointment> Appointments { get; set; }
    }
}
