namespace HealthNexus.ApplicationLayer.Rooms.ReadModels;

public sealed class RoomReadModel
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int CurrentOccupancy { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal DailyRate { get; set; }
    public string Facilities { get; set; } = string.Empty;
    public int? CurrentPatientId { get; set; }
    public string? CurrentPatientName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
