using EventParkingSystem.DTOs;
using EventParkingSystem.Repositories;
using Microsoft.Extensions.Options;

namespace EventParkingSystem.Services;

public class BookingSettings
{
    public int HoldMinutes { get; set; } = 15;
}

public interface IBookingService
{
    Task<BookingResponseDto> CreateAsync(int customerId, CreateBookingDto dto);
    Task<BookingResponseDto> GetByIdAsync(int bookingId, int requestingCustomerId, bool isAdmin);
    Task<List<BookingResponseDto>> GetByCustomerAsync(int customerId);
    Task<List<BookingResponseDto>> GetByEventAsync(int eventId);
    Task<HoldStatusDto> GetHoldStatusAsync(int bookingId);
    Task CancelAsync(int bookingId, int requestingCustomerId, bool isAdmin);
}

public class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepo;
    private readonly IEventRepository _eventRepo;
    private readonly INotificationService _notifications;
    private readonly BookingSettings _settings;

    public BookingService(IBookingRepository bookingRepo, IEventRepository eventRepo,
        INotificationService notifications, IOptions<BookingSettings> settings)
    {
        _bookingRepo = bookingRepo;
        _eventRepo = eventRepo;
        _notifications = notifications;
        _settings = settings.Value;
    }

    public async Task<BookingResponseDto> CreateAsync(int customerId, CreateBookingDto dto)
    {
        // Rule: a booking must contain at least one seat.
        if (dto.SeatIds == null || dto.SeatIds.Count == 0)
            throw new ServiceException("A booking must include at least one seat.");

        if (dto.SeatIds.Distinct().Count() != dto.SeatIds.Count)
            throw new ServiceException("Duplicate seats in the same booking are not allowed.");

        _ = await _eventRepo.GetByIdAsync(dto.EventId) ?? throw new ServiceException("Event not found.", 404);

        try
        {
            var result = await _bookingRepo.CreateWithHoldAsync(
                customerId, dto.EventId, dto.SeatIds, dto.ParkingSlotId, _settings.HoldMinutes);

            await _notifications.CreateAsync(
                customerId,
                "Booking Held",
                $"Booking {result.BookingNumber} is on hold. Complete payment within {_settings.HoldMinutes} minutes to confirm it.",
                "Update");

            return await BuildResponseAsync(result.BookingId);
        }
        catch (InvalidOperationException ex)
        {
            // Seat/slot no longer available — surface as a 409 Conflict for the frontend to show
            // "someone just took that seat" messaging.
            throw new ServiceException(ex.Message, 409);
        }
    }

    public async Task<BookingResponseDto> GetByIdAsync(int bookingId, int requestingCustomerId, bool isAdmin)
    {
        var booking = await _bookingRepo.GetByIdAsync(bookingId) ?? throw new ServiceException("Booking not found.", 404);
        if (!isAdmin && booking.CustomerId != requestingCustomerId)
            throw new ServiceException("You do not have access to this booking.", 403);

        return await BuildResponseAsync(bookingId);
    }

    public async Task<List<BookingResponseDto>> GetByCustomerAsync(int customerId)
    {
        var bookings = await _bookingRepo.GetByCustomerIdAsync(customerId);
        var result = new List<BookingResponseDto>();
        foreach (var b in bookings) result.Add(await BuildResponseAsync(b.BookingId));
        return result;
    }

    public async Task<List<BookingResponseDto>> GetByEventAsync(int eventId)
    {
        var bookings = await _bookingRepo.GetByEventIdAsync(eventId);
        var result = new List<BookingResponseDto>();
        foreach (var b in bookings) result.Add(await BuildResponseAsync(b.BookingId));
        return result;
    }

    public async Task<HoldStatusDto> GetHoldStatusAsync(int bookingId)
    {
        var booking = await _bookingRepo.GetByIdAsync(bookingId) ?? throw new ServiceException("Booking not found.", 404);
        var secondsRemaining = 0;
        if (booking.Status == "Pending" && booking.HoldExpiresAt.HasValue)
        {
            var remaining = booking.HoldExpiresAt.Value - DateTime.UtcNow;
            secondsRemaining = remaining.TotalSeconds > 0 ? (int)remaining.TotalSeconds : 0;
        }
        return new HoldStatusDto { Status = booking.Status, HoldExpiresAt = booking.HoldExpiresAt, SecondsRemaining = secondsRemaining };
    }

    public async Task CancelAsync(int bookingId, int requestingCustomerId, bool isAdmin)
    {
        var booking = await _bookingRepo.GetByIdAsync(bookingId) ?? throw new ServiceException("Booking not found.", 404);
        if (!isAdmin && booking.CustomerId != requestingCustomerId)
            throw new ServiceException("You do not have access to this booking.", 403);

        if (booking.Status is "Cancelled" or "Expired")
            throw new ServiceException("This booking is already cancelled or expired.", 400);

        await _bookingRepo.CancelAsync(bookingId);
        await _notifications.CreateAsync(
            booking.CustomerId, "Booking Cancelled",
            $"Booking {booking.BookingNumber} was cancelled. Seats and parking have been released.", "Cancellation");
    }

    private async Task<BookingResponseDto> BuildResponseAsync(int bookingId)
    {
        var booking = await _bookingRepo.GetByIdAsync(bookingId) ?? throw new ServiceException("Booking not found.", 404);
        var seatCodes = await _bookingRepo.GetSeatCodesAsync(bookingId);
        var parkingSlot = await _bookingRepo.GetParkingSlotNumberAsync(bookingId);
        var ev = await _eventRepo.GetByIdAsync(booking.EventId);

        return new BookingResponseDto
        {
            BookingId = booking.BookingId,
            BookingNumber = booking.BookingNumber,
            EventId = booking.EventId,
            EventName = ev?.Name ?? "",
            EventDate = ev?.EventDate ?? DateTime.MinValue,
            Status = booking.Status,
            HoldExpiresAt = booking.HoldExpiresAt,
            TotalAmount = booking.TotalAmount,
            SeatCodes = seatCodes,
            ParkingSlotNumber = parkingSlot,
            CreatedAt = booking.CreatedAt
        };
    }
}
