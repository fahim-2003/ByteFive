namespace EventParkingSystem.Models;

public class Seat
{
    public int SeatId { get; set; }
    public int EventId { get; set; }
    public string RowLabel { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public string SeatCode { get; set; } = string.Empty;
    public string SeatType { get; set; } = "Standard";
    public decimal? PriceOverride { get; set; }
    public string Status { get; set; } = "Available"; // Available / Held / Booked
}

public class ParkingSlot
{
    public int ParkingSlotId { get; set; }
    public int EventId { get; set; }
    public string? Zone { get; set; }
    public string SlotNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "Available"; // Available / Held / Reserved
}
