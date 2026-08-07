using EventParkingSystem.DTOs;
using EventParkingSystem.Models;
using EventParkingSystem.Repositories;

namespace EventParkingSystem.Services;

public interface IEventService
{
    Task<List<EventResponseDto>> GetAllAsync(EventFilterDto filter);
    Task<EventResponseDto> GetByIdAsync(int eventId);
    Task<int> CreateAsync(CreateEventDto dto);
    Task UpdateAsync(int eventId, CreateEventDto dto);
    Task DeleteAsync(int eventId);
}

public class EventService : IEventService
{
    private readonly IEventRepository _eventRepo;
    private readonly IVenueRepository _venueRepo;
    private readonly IBookingRepository _bookingRepo;
    private readonly INotificationService _notifications;

    public EventService(IEventRepository eventRepo, IVenueRepository venueRepo,
        IBookingRepository bookingRepo, INotificationService notifications)
    {
        _eventRepo = eventRepo;
        _venueRepo = venueRepo;
        _bookingRepo = bookingRepo;
        _notifications = notifications;
    }

    public async Task<List<EventResponseDto>> GetAllAsync(EventFilterDto filter)
    {
        var events = await _eventRepo.GetAllAsync(filter);
        var result = new List<EventResponseDto>();
        foreach (var e in events)
            result.Add(await ToDtoAsync(e));
        return result;
    }

    public async Task<EventResponseDto> GetByIdAsync(int eventId)
    {
        var e = await _eventRepo.GetByIdAsync(eventId) ?? throw new ServiceException("Event not found.", 404);
        return await ToDtoAsync(e);
    }

    public async Task<int> CreateAsync(CreateEventDto dto)
    {
        var (start, end) = ParseAndValidateTimes(dto);
        var venue = await _venueRepo.GetByIdAsync(dto.VenueId) ?? throw new ServiceException("Venue not found.", 404);
        _ = await _venueRepo.GetCategoryByIdAsync(dto.CategoryId) ?? throw new ServiceException("Category not found.", 404);

        ValidateCapacity(dto.Capacity, venue.Capacity);

        // Rule: two events cannot overlap at the same venue.
        var available = await _venueRepo.IsAvailableAsync(dto.VenueId, dto.EventDate, start, end, null);
        if (!available)
            throw new ServiceException("Venue is already booked for an overlapping date/time.", 409);

        var ev = MapToModel(dto, start, end);
        return await _eventRepo.CreateAsync(ev);
    }

    public async Task UpdateAsync(int eventId, CreateEventDto dto)
    {
        var existing = await _eventRepo.GetByIdAsync(eventId) ?? throw new ServiceException("Event not found.", 404);
        var (start, end) = ParseAndValidateTimes(dto);
        var venue = await _venueRepo.GetByIdAsync(dto.VenueId) ?? throw new ServiceException("Venue not found.", 404);
        _ = await _venueRepo.GetCategoryByIdAsync(dto.CategoryId) ?? throw new ServiceException("Category not found.", 404);

        ValidateCapacity(dto.Capacity, venue.Capacity);

        // Rule: capacity cannot drop below seats already booked.
        var bookedSeats = await _eventRepo.CountBookedSeatsAsync(eventId);
        if (dto.Capacity < bookedSeats)
            throw new ServiceException($"Capacity cannot be less than the {bookedSeats} seats already booked.", 400);

        // Rule: overlap check excluding this event itself.
        var available = await _venueRepo.IsAvailableAsync(dto.VenueId, dto.EventDate, start, end, eventId);
        if (!available)
            throw new ServiceException("Venue is already booked for an overlapping date/time.", 409);

        var ev = MapToModel(dto, start, end);
        ev.EventId = eventId;
        await _eventRepo.UpdateAsync(ev);

        // Rule: notifications are triggered as a side effect of the action that caused them —
        // here, notify every customer with an active booking that this event's details changed.
        var affectedBookings = await _bookingRepo.GetByEventIdAsync(eventId);
        foreach (var booking in affectedBookings.Where(b => b.Status is "Pending" or "Confirmed"))
        {
            await _notifications.CreateAsync(
                booking.CustomerId, "Event Updated",
                $"Details for \"{ev.Name}\" have changed. Please review your booking {booking.BookingNumber}.",
                "Update");
        }
    }

    public async Task DeleteAsync(int eventId)
    {
        _ = await _eventRepo.GetByIdAsync(eventId) ?? throw new ServiceException("Event not found.", 404);

        // Recommended safeguard: don't delete an event that has active bookings.
        var activeBookings = await _eventRepo.CountActiveBookingsAsync(eventId);
        if (activeBookings > 0)
            throw new ServiceException("Cannot delete event: it has active bookings.", 409);

        await _eventRepo.DeleteAsync(eventId);
    }

    private static (TimeSpan start, TimeSpan end) ParseAndValidateTimes(CreateEventDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ServiceException("Event name is required.");
        if (!TimeSpan.TryParse(dto.StartTime, out var start) || !TimeSpan.TryParse(dto.EndTime, out var end))
            throw new ServiceException("StartTime/EndTime must be in HH:mm format.");
        if (end <= start)
            throw new ServiceException("EndTime must be after StartTime.");
        if (dto.TicketPrice < 0 || dto.ParkingFee < 0)
            throw new ServiceException("Prices cannot be negative.");
        if (dto.Capacity <= 0)
            throw new ServiceException("Capacity must be greater than zero.");
        return (start, end);
    }

    private static void ValidateCapacity(int requestedCapacity, int venueCapacity)
    {
        // Rule: Event Capacity must not exceed the venue's total Capacity.
        if (requestedCapacity > venueCapacity)
            throw new ServiceException($"Event capacity ({requestedCapacity}) cannot exceed venue capacity ({venueCapacity}).", 400);
    }

    private static EventItem MapToModel(CreateEventDto dto, TimeSpan start, TimeSpan end) => new EventItem
    {
        Name = dto.Name.Trim(),
        VenueId = dto.VenueId,
        CategoryId = dto.CategoryId,
        EventDate = dto.EventDate,
        StartTime = start,
        EndTime = end,
        TicketPrice = dto.TicketPrice,
        ParkingFee = dto.ParkingFee,
        Capacity = dto.Capacity
    };

    private async Task<EventResponseDto> ToDtoAsync(EventItem e)
    {
        var booked = await _eventRepo.CountBookedSeatsAsync(e.EventId);
        return new EventResponseDto
        {
            EventId = e.EventId,
            Name = e.Name,
            VenueId = e.VenueId,
            VenueName = e.VenueName ?? "",
            CategoryId = e.CategoryId,
            CategoryName = e.CategoryName ?? "",
            EventDate = e.EventDate,
            StartTime = e.StartTime.ToString(@"hh\:mm"),
            EndTime = e.EndTime.ToString(@"hh\:mm"),
            TicketPrice = e.TicketPrice,
            ParkingFee = e.ParkingFee,
            Capacity = e.Capacity,
            SeatsBooked = booked
        };
    }
}
