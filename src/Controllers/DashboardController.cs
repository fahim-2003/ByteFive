using System.Security.Claims;
using EventParkingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventParkingSystem.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _service;
    public DashboardController(IDashboardService service) => _service = service;

    // GET /api/dashboard/customer/{customerId}
    [HttpGet("customer/{customerId:int}")]
    public async Task<IActionResult> GetCustomerDashboard(int customerId)
    {
        if (!User.IsInRole("Admin") && CurrentCustomerId() != customerId)
            return Forbid();
        return Ok(await _service.GetCustomerDashboardAsync(customerId));
    }

    // GET /api/dashboard/admin
    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAdminDashboard() => Ok(await _service.GetAdminDashboardAsync());

    private int CurrentCustomerId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
