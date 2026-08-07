using EventParkingSystem.DTOs;
using EventParkingSystem.Models;
using EventParkingSystem.Repositories;

namespace EventParkingSystem.Services;

public interface IVenueService
{
    Task<List<VenueResponseDto>> GetAllAsync();
    Task<VenueResponseDto> GetByIdAsync(int venueId);
    Task<int> CreateAsync(VenueDto dto);
    Task UpdateAsync(int venueId, VenueDto dto);
    Task DeleteAsync(int venueId);
    Task<object> CheckAvailabilityAsync(int? venueId, DateTime date, string startTime, string endTime);

    // Categories
    Task<List<CategoryResponseDto>> GetAllCategoriesAsync();
    Task<int> CreateCategoryAsync(CategoryDto dto);
    Task UpdateCategoryAsync(int categoryId, CategoryDto dto);
    Task DeleteCategoryAsync(int categoryId);
}

public class VenueService : IVenueService
{
    private readonly IVenueRepository _repo;
    public VenueService(IVenueRepository repo) => _repo = repo;

    public async Task<List<VenueResponseDto>> GetAllAsync()
    {
        var venues = await _repo.GetAllAsync();
        return venues.Select(ToDto).ToList();
    }

    public async Task<VenueResponseDto> GetByIdAsync(int venueId)
    {
        var v = await _repo.GetByIdAsync(venueId) ?? throw new ServiceException("Venue not found.", 404);
        return ToDto(v);
    }

    public async Task<int> CreateAsync(VenueDto dto)
    {
        Validate(dto);
        var venue = new Venue { Name = dto.Name.Trim(), Address = dto.Address.Trim(), Capacity = dto.Capacity };
        return await _repo.CreateAsync(venue);
    }

    public async Task UpdateAsync(int venueId, VenueDto dto)
    {
        Validate(dto);
        _ = await _repo.GetByIdAsync(venueId) ?? throw new ServiceException("Venue not found.", 404);
        var venue = new Venue { VenueId = venueId, Name = dto.Name.Trim(), Address = dto.Address.Trim(), Capacity = dto.Capacity };
        await _repo.UpdateAsync(venue);
    }

    public async Task DeleteAsync(int venueId)
    {
        _ = await _repo.GetByIdAsync(venueId) ?? throw new ServiceException("Venue not found.", 404);

        // Rule: a venue cannot be deleted while it has upcoming events scheduled.
        var upcoming = await _repo.CountUpcomingEventsAsync(venueId);
        if (upcoming > 0)
            throw new ServiceException("Cannot delete venue: it has upcoming events scheduled.", 409);

        await _repo.DeleteAsync(venueId);
    }

    public async Task<object> CheckAvailabilityAsync(int? venueId, DateTime date, string startTime, string endTime)
    {
        var start = TimeSpan.Parse(startTime);
        var end = TimeSpan.Parse(endTime);
        if (end <= start)
            throw new ServiceException("endTime must be after startTime.");

        if (venueId.HasValue)
        {
            var venue = await _repo.GetByIdAsync(venueId.Value) ?? throw new ServiceException("Venue not found.", 404);
            var available = await _repo.IsAvailableAsync(venueId.Value, date, start, end, null);
            return new VenueAvailabilityResponseDto { VenueId = venue.VenueId, Name = venue.Name, IsAvailable = available };
        }

        // No venueId supplied -> return all venues with their availability for the requested window.
        var all = await _repo.GetAllAsync();
        var results = new List<VenueAvailabilityResponseDto>();
        foreach (var v in all)
        {
            var available = await _repo.IsAvailableAsync(v.VenueId, date, start, end, null);
            results.Add(new VenueAvailabilityResponseDto { VenueId = v.VenueId, Name = v.Name, IsAvailable = available });
        }
        return results;
    }

    private static void Validate(VenueDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Address))
            throw new ServiceException("Name and Address are required.");
        if (dto.Capacity <= 0)
            throw new ServiceException("Capacity must be greater than zero.");
    }

    private static VenueResponseDto ToDto(Venue v) => new VenueResponseDto
    {
        VenueId = v.VenueId,
        Name = v.Name,
        Address = v.Address,
        Capacity = v.Capacity,
        CreatedAt = v.CreatedAt
    };

    // ---------------- Categories ----------------

    public async Task<List<CategoryResponseDto>> GetAllCategoriesAsync()
    {
        var cats = await _repo.GetAllCategoriesAsync();
        return cats.Select(c => new CategoryResponseDto { CategoryId = c.CategoryId, Name = c.Name }).ToList();
    }

    public async Task<int> CreateCategoryAsync(CategoryDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ServiceException("Category name is required.");
        return await _repo.CreateCategoryAsync(dto.Name.Trim());
    }

    public async Task UpdateCategoryAsync(int categoryId, CategoryDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ServiceException("Category name is required.");
        _ = await _repo.GetCategoryByIdAsync(categoryId) ?? throw new ServiceException("Category not found.", 404);
        await _repo.UpdateCategoryAsync(categoryId, dto.Name.Trim());
    }

    public async Task DeleteCategoryAsync(int categoryId)
    {
        _ = await _repo.GetCategoryByIdAsync(categoryId) ?? throw new ServiceException("Category not found.", 404);

        // Rule: a category cannot be deleted if assigned to existing events.
        var inUse = await _repo.CountEventsUsingCategoryAsync(categoryId);
        if (inUse > 0)
            throw new ServiceException("Cannot delete category: it is assigned to existing events.", 409);

        await _repo.DeleteCategoryAsync(categoryId);
    }
}
