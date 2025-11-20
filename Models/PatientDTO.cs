namespace HealthNexus.Models.DTOs
{
    // Shape of data sent between UI and backend
    public class PatientDTO
    {
        public string FullName { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string ContactNumber { get; set; }
        public string Address { get; set; }
        public string MedicalHistory { get; set; }
        public int AssignedDoctorId { get; set; }
    }
}
    
