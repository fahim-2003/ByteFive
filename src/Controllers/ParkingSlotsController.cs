using EventParkingSystem.DTOs;
using EventParkingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventParkingSystem.Controllers;

[ApiController]
[Route("api/events/{eventId:int}/parking-slots")]
public class ParkingSlotsController : ControllerBase
{
    private readonly IParkingService _service;
    public ParkingSlotsController(IParkingService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetLayout(int eventId) => Ok(await _service.GetLayoutAsync(eventId));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GenerateLayout(int eventId, [FromBody] GenerateParkingLayoutDto dto)
    {
        await _service.GenerateLayoutAsync(eventId, dto);
        return Ok(new ApiResponseDto { Success = true, Message = "Parking layout generated." });
    }

    [HttpDelete("{slotId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteSlot(int eventId, int slotId)
    {
        await _service.DeleteSlotAsync(eventId, slotId);
        return Ok(new ApiResponseDto { Success = true, Message = "Parking slot removed." });
    }
}
