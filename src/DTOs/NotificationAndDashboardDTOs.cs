namespace EventParkingSystem.DTOs;

// ---------------- Module 8: Notifications ----------------

public class NotificationResponseDto
{
    public int NotificationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ---------------- Section 5: Dashboards ----------------

public class CustomerDashboardDto
{
    public List<BookingResponseDto> UpcomingBookings { get; set; } = new();
    public List<BookingResponseDto> ReservedParking { get; set; } = new(); // bookings that include a parking slot
    public List<PaymentResponseDto> RecentPayments { get; set; } = new();
    public int UnreadNotificationCount { get; set; }
}

public class AdminDashboardDto
{
    public int TotalEvents { get; set; }
    public int TotalBookings { get; set; }
    public int AvailableSeats { get; set; }
    public int OccupiedParkingSlots { get; set; }
    public decimal TotalRevenue { get; set; }
    public int TotalCustomers { get; set; }
}
