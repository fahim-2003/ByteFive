using EventParkingSystem.DTOs;
using EventParkingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventParkingSystem.Controllers;

[ApiController]
[Route("api/venues")]
public class VenuesController : ControllerBase
{
    private readonly IVenueService _service;
    public VenuesController(IVenueService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(int id) => Ok(await _service.GetByIdAsync(id));

    [HttpGet("available")]
    [AllowAnonymous]
    public async Task<IActionResult> CheckAvailability(
        [FromQuery] DateTime date, [FromQuery] string startTime, [FromQuery] string endTime, [FromQuery] int? venueId)
    {
        var result = await _service.CheckAvailabilityAsync(venueId, date, startTime, endTime);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] VenueDto dto)
    {
        var id = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id }, new { venueId = id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] VenueDto dto)
    {
        await _service.UpdateAsync(id, dto);
        return Ok(new ApiResponseDto { Success = true, Message = "Venue updated." });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id);
        return Ok(new ApiResponseDto { Success = true, Message = "Venue deleted." });
    }
}

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly IVenueService _service;
    public CategoriesController(IVenueService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllCategoriesAsync());

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CategoryDto dto)
    {
        var id = await _service.CreateCategoryAsync(dto);
        return Created($"/api/categories/{id}", new { categoryId = id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] CategoryDto dto)
    {
        await _service.UpdateCategoryAsync(id, dto);
        return Ok(new ApiResponseDto { Success = true, Message = "Category updated." });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteCategoryAsync(id);
        return Ok(new ApiResponseDto { Success = true, Message = "Category deleted." });
    }
}
