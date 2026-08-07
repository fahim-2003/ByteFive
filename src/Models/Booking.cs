namespace EventParkingSystem.Models;

public class Booking
{
    public int BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public int EventId { get; set; }
    public string Status { get; set; } = "Pending"; // Pending/Confirmed/Cancelled/Expired
    public DateTime? HoldExpiresAt { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class Payment
{
    public int PaymentId { get; set; }
    public int BookingId { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Completed";
    public DateTime PaidAt { get; set; }
}
