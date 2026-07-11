namespace HealthNexus.Models
{
    public class Bill
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; }
        public int? TreatmentId { get; set; }
        public Treatment Treatment { get; set; }
        public string BillNumber { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount => TotalAmount - PaidAmount;
        public string Status { get; set; } // Pending, Partial, Paid, Overdue
        public string Description { get; set; }
        public bool IsLowCostApplied { get; set; }
        public decimal DiscountPercentage { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
