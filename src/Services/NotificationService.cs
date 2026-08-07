using EventParkingSystem.DTOs;
using EventParkingSystem.Repositories;

namespace EventParkingSystem.Services;

public interface INotificationService
{
    // Internal use only — called by other services as a side effect of their own actions.
    // Deliberately NOT exposed via any public "create notification" endpoint (BRD Module 8 rule).
    Task CreateAsync(int customerId, string title, string message, string type);

    Task<List<NotificationResponseDto>> GetByCustomerAsync(int customerId);
    Task MarkAsReadAsync(int notificationId, int customerId);
}

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _repo;
    public NotificationService(INotificationRepository repo) => _repo = repo;

    public Task CreateAsync(int customerId, string title, string message, string type) =>
        _repo.CreateAsync(customerId, title, message, type);

    public async Task<List<NotificationResponseDto>> GetByCustomerAsync(int customerId)
    {
        var notifications = await _repo.GetByCustomerIdAsync(customerId);
        return notifications.Select(n => new NotificationResponseDto
        {
            NotificationId = n.NotificationId,
            Title = n.Title,
            Message = n.Message,
            Type = n.Type,
            IsRead = n.IsRead,
            CreatedAt = n.CreatedAt
        }).ToList();
    }

    public Task MarkAsReadAsync(int notificationId, int customerId) =>
        _repo.MarkAsReadAsync(notificationId, customerId);
}
