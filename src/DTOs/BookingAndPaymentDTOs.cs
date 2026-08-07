namespace EventParkingSystem.DTOs;

// ---------------- Module 6: Bookings ----------------

public class CreateBookingDto
{
    public int EventId { get; set; }
    public List<int> SeatIds { get; set; } = new();
    public int? ParkingSlotId { get; set; }
}

public class BookingResponseDto
{
    public int BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public int EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? HoldExpiresAt { get; set; }
    public decimal TotalAmount { get; set; }
    public List<string> SeatCodes { get; set; } = new();
    public string? ParkingSlotNumber { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class HoldStatusDto
{
    public string Status { get; set; } = string.Empty;
    public DateTime? HoldExpiresAt { get; set; }
    public int SecondsRemaining { get; set; }
}

// ---------------- Module 7: Payments ----------------

public class PaymentDueDto
{
    public int BookingId { get; set; }
    public decimal AmountDue { get; set; }
    public bool IsPaid { get; set; }
}

public class PaymentResponseDto
{
    public int PaymentId { get; set; }
    public int BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime PaidAt { get; set; }
}
