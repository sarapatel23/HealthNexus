namespace HealthNexus.Models
{
    public class Treatment
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; }
        public int DoctorId { get; set; }
        public User Doctor { get; set; }
        public string TreatmentName { get; set; }
        public string Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string Status { get; set; } // Ongoing, Completed, On Hold
        public decimal TotalCost { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingBalance => TotalCost - PaidAmount;
        public bool IsLowCostSupport { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
