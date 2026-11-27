namespace HealthNexus.Models
{
    public class Report
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; }
        public int DoctorId { get; set; }
        public User Doctor { get; set; }
        public string ReportType { get; set; } // Lab, Imaging, Pathology, etc.
        public string ReportTitle { get; set; }
        public string Content { get; set; }
        public DateTime ReportDate { get; set; }
        public string Status { get; set; } // Pending, Reviewed, Finalized
        public string FileUrl { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
