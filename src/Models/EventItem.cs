namespace EventParkingSystem.Models;

public class EventItem
{
    public int EventId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int VenueId { get; set; }
    public int CategoryId { get; set; }
    public DateTime EventDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public decimal TicketPrice { get; set; }
    public decimal ParkingFee { get; set; }
    public int Capacity { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Populated by joins for read endpoints
    public string? VenueName { get; set; }
    public string? CategoryName { get; set; }
}
