using System.Security.Claims;
using EventParkingSystem.DTOs;
using EventParkingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventParkingSystem.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _service;
    public CustomersController(ICustomerService service) => _service = service;

    // POST /api/customers/register
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterCustomerDto dto)
    {
        var id = await _service.RegisterAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id }, new
        {
            customerId = id,
            message = "Registration successful. Please check your email to verify your account."
        });
    }

    // GET /api/customers/{id}
    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<IActionResult> GetById(int id)
    {
        // Customers may only view their own profile; admins may view any.
        if (!IsAdmin() && CurrentCustomerId() != id)
            return Forbid();

        var profile = await _service.GetProfileAsync(id);
        return Ok(profile);
    }

    // PUT /api/customers/{id}
    [HttpPut("{id:int}")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile(int id, [FromBody] UpdateCustomerDto dto)
    {
        if (!IsAdmin() && CurrentCustomerId() != id)
            return Forbid();

        await _service.UpdateProfileAsync(id, dto);
        return Ok(new ApiResponseDto { Success = true, Message = "Profile updated." });
    }

    // GET /api/customers?search=
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Search([FromQuery] string? search)
    {
        var results = await _service.SearchAsync(search);
        return Ok(results);
    }

    // DELETE /api/customers/{id}  (deactivate)
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Deactivate(int id)
    {
        await _service.DeactivateAsync(id);
        return Ok(new ApiResponseDto { Success = true, Message = "Customer deactivated." });
    }

    // POST /api/customers/{id}/reactivate
    [HttpPost("{id:int}/reactivate")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Reactivate(int id)
    {
        await _service.ReactivateAsync(id);
        return Ok(new ApiResponseDto { Success = true, Message = "Customer reactivated." });
    }

    private bool IsAdmin() => User.IsInRole("Admin");

    private int CurrentCustomerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
