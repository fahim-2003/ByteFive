using EventParkingSystem.DTOs;
using EventParkingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventParkingSystem.Controllers;

[ApiController]
[Route("api/events/{eventId:int}/seats")]
public class SeatsController : ControllerBase
{
    private readonly ISeatService _service;
    public SeatsController(ISeatService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetMap(int eventId) => Ok(await _service.GetMapAsync(eventId));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GenerateMap(int eventId, [FromBody] GenerateSeatMapDto dto)
    {
        await _service.GenerateMapAsync(eventId, dto);
        return Ok(new ApiResponseDto { Success = true, Message = "Seat map generated." });
    }

    [HttpPut("{seatId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateSeat(int eventId, int seatId, [FromBody] UpdateSeatDto dto)
    {
        await _service.UpdateSeatAsync(eventId, seatId, dto);
        return Ok(new ApiResponseDto { Success = true, Message = "Seat updated." });
    }

    [HttpDelete("{seatId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteSeat(int eventId, int seatId)
    {
        await _service.DeleteSeatAsync(eventId, seatId);
        return Ok(new ApiResponseDto { Success = true, Message = "Seat removed." });
    }
}
