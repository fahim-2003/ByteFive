namespace EventParkingSystem.DTOs;

public class CreateEventDto
{
    public string Name { get; set; } = string.Empty;
    public int VenueId { get; set; }
    public int CategoryId { get; set; }
    public DateTime EventDate { get; set; }
    public string StartTime { get; set; } = string.Empty; // "HH:mm"
    public string EndTime { get; set; } = string.Empty;
    public decimal TicketPrice { get; set; }
    public decimal ParkingFee { get; set; }
    public int Capacity { get; set; }
}

public class EventResponseDto
{
    public int EventId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public decimal TicketPrice { get; set; }
    public decimal ParkingFee { get; set; }
    public int Capacity { get; set; }
    public int SeatsBooked { get; set; }
}

public class EventFilterDto
{
    public string? Name { get; set; }
    public DateTime? Date { get; set; }
    public int? VenueId { get; set; }
    public int? CategoryId { get; set; }
}
