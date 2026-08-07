namespace EventParkingSystem.Models;

public class Notification
{
    public int NotificationId { get; set; }
    public int CustomerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Confirmation/Cancellation/Reminder/Update
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}
