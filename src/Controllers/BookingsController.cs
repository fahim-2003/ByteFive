using System.Security.Claims;
using EventParkingSystem.DTOs;
using EventParkingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventParkingSystem.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _service;
    public BookingsController(IBookingService service) => _service = service;

    // POST /api/bookings
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBookingDto dto)
    {
        var result = await _service.CreateAsync(CurrentCustomerId(), dto);
        return CreatedAtAction(nameof(GetById), new { id = result.BookingId }, result);
    }

    // GET /api/bookings/customer/{customerId}
    [HttpGet("customer/{customerId:int}")]
    public async Task<IActionResult> GetByCustomer(int customerId)
    {
        if (!IsAdmin() && CurrentCustomerId() != customerId)
            return Forbid();
        return Ok(await _service.GetByCustomerAsync(customerId));
    }

    // GET /api/bookings/{id}
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id) =>
        Ok(await _service.GetByIdAsync(id, CurrentCustomerId(), IsAdmin()));

    // GET /api/bookings/{id}/hold-status
    [HttpGet("{id:int}/hold-status")]
    public async Task<IActionResult> GetHoldStatus(int id) => Ok(await _service.GetHoldStatusAsync(id));

    // DELETE /api/bookings/{id}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id)
    {
        await _service.CancelAsync(id, CurrentCustomerId(), IsAdmin());
        return Ok(new ApiResponseDto { Success = true, Message = "Booking cancelled. Seats and parking released." });
    }

    // GET /api/bookings?eventId=
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetByEvent([FromQuery] int eventId) => Ok(await _service.GetByEventAsync(eventId));

    private bool IsAdmin() => User.IsInRole("Admin");
    private int CurrentCustomerId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
