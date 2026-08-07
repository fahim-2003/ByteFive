using System.Security.Claims;
using EventParkingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventParkingSystem.Controllers;

// Note: there is deliberately NO public POST endpoint here. Per BRD Module 8, notifications are
// only ever created internally (NotificationService.CreateAsync) as a side effect of another
// module's action — booking creation, payment, cancellation — never directly by a customer or admin.
[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _service;
    public NotificationsController(INotificationService service) => _service = service;

    // GET /api/notifications/customer/{customerId}
    [HttpGet("customer/{customerId:int}")]
    public async Task<IActionResult> GetByCustomer(int customerId)
    {
        if (!IsAdmin() && CurrentCustomerId() != customerId)
            return Forbid();
        return Ok(await _service.GetByCustomerAsync(customerId));
    }

    // PUT /api/notifications/{id}/read
    [HttpPut("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        await _service.MarkAsReadAsync(id, CurrentCustomerId());
        return Ok(new { success = true, message = "Notification marked as read." });
    }

    private bool IsAdmin() => User.IsInRole("Admin");
    private int CurrentCustomerId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
