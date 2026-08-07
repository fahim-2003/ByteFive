namespace EventParkingSystem.DTOs;

// ---------------- Module 4: Seats ----------------

public class GenerateSeatMapDto
{
    public List<SeatRowConfigDto> Rows { get; set; } = new();
}

public class SeatRowConfigDto
{
    public string RowLabel { get; set; } = string.Empty;
    public int SeatCount { get; set; }
    public string SeatType { get; set; } = "Standard";
    public decimal? PriceOverride { get; set; }
}

public class SeatResponseDto
{
    public int SeatId { get; set; }
    public string RowLabel { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public string SeatCode { get; set; } = string.Empty;
    public string SeatType { get; set; } = string.Empty;
    public decimal? PriceOverride { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class UpdateSeatDto
{
    public string SeatType { get; set; } = "Standard";
    public decimal? PriceOverride { get; set; }
}

// ---------------- Module 5: Parking ----------------

public class GenerateParkingLayoutDto
{
    public List<ParkingZoneConfigDto> Zones { get; set; } = new();
}

public class ParkingZoneConfigDto
{
    public string? Zone { get; set; }
    public int SlotCount { get; set; }
}

public class ParkingSlotResponseDto
{
    public int ParkingSlotId { get; set; }
    public string? Zone { get; set; }
    public string SlotNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class UpdateParkingSlotDto
{
    public string Status { get; set; } = "Available";
}
