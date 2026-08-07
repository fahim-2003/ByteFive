using System.Security.Claims;
using EventParkingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventParkingSystem.Controllers;

[ApiController]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _service;
    public PaymentsController(IPaymentService service) => _service = service;

    // GET /api/bookings/{id}/payment
    [HttpGet("api/bookings/{id:int}/payment")]
    public async Task<IActionResult> GetAmountDue(int id) =>
        Ok(await _service.GetAmountDueAsync(id, CurrentCustomerId(), IsAdmin()));

    // POST /api/bookings/{id}/payment
    [HttpPost("api/bookings/{id:int}/payment")]
    public async Task<IActionResult> Pay(int id) =>
        Ok(await _service.PayAsync(id, CurrentCustomerId(), IsAdmin()));

    // GET /api/payments/customer/{customerId}
    [HttpGet("api/payments/customer/{customerId:int}")]
    public async Task<IActionResult> GetByCustomer(int customerId)
    {
        if (!IsAdmin() && CurrentCustomerId() != customerId)
            return Forbid();
        return Ok(await _service.GetByCustomerAsync(customerId));
    }

    // GET /api/payments/{id}/receipt
    [HttpGet("api/payments/{id:int}/receipt")]
    public async Task<IActionResult> GetReceipt(int id) =>
        Ok(await _service.GetReceiptAsync(id, CurrentCustomerId(), IsAdmin()));

    private bool IsAdmin() => User.IsInRole("Admin");
    private int CurrentCustomerId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
