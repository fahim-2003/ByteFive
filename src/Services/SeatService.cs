using EventParkingSystem.DTOs;
using EventParkingSystem.Models;
using EventParkingSystem.Repositories;

namespace EventParkingSystem.Services;

public interface ISeatService
{
    Task<List<SeatResponseDto>> GetMapAsync(int eventId);
    Task GenerateMapAsync(int eventId, GenerateSeatMapDto dto);
    Task UpdateSeatAsync(int eventId, int seatId, UpdateSeatDto dto);
    Task DeleteSeatAsync(int eventId, int seatId);
}

public class SeatService : ISeatService
{
    private readonly ISeatRepository _seatRepo;
    private readonly IEventRepository _eventRepo;

    public SeatService(ISeatRepository seatRepo, IEventRepository eventRepo)
    {
        _seatRepo = seatRepo;
        _eventRepo = eventRepo;
    }

    public async Task<List<SeatResponseDto>> GetMapAsync(int eventId)
    {
        _ = await _eventRepo.GetByIdAsync(eventId) ?? throw new ServiceException("Event not found.", 404);
        var seats = await _seatRepo.GetByEventIdAsync(eventId);
        return seats.Select(ToDto).ToList();
    }

    public async Task GenerateMapAsync(int eventId, GenerateSeatMapDto dto)
    {
        var ev = await _eventRepo.GetByIdAsync(eventId) ?? throw new ServiceException("Event not found.", 404);

        var existingCount = await _seatRepo.CountByEventIdAsync(eventId);
        if (existingCount > 0)
            throw new ServiceException("Seat map already exists for this event. Delete individual seats to modify it.", 409);

        if (dto.Rows == null || dto.Rows.Count == 0)
            throw new ServiceException("At least one row configuration is required.");

        var seats = new List<Seat>();
        foreach (var row in dto.Rows)
        {
            if (string.IsNullOrWhiteSpace(row.RowLabel) || row.SeatCount <= 0)
                throw new ServiceException("Each row needs a RowLabel and a positive SeatCount.");

            for (int i = 1; i <= row.SeatCount; i++)
            {
                seats.Add(new Seat
                {
                    RowLabel = row.RowLabel.Trim().ToUpperInvariant(),
                    SeatNumber = i,
                    SeatCode = $"{row.RowLabel.Trim().ToUpperInvariant()}{i}",
                    SeatType = string.IsNullOrWhiteSpace(row.SeatType) ? "Standard" : row.SeatType,
                    PriceOverride = row.PriceOverride
                });
            }
        }

        // Rule: total seat count generated must exactly match the event's configured Capacity.
        if (seats.Count != ev.Capacity)
            throw new ServiceException(
                $"Generated seat count ({seats.Count}) must exactly match the event's Capacity ({ev.Capacity}).", 400);

        await _seatRepo.BulkInsertAsync(eventId, seats);
    }

    public async Task UpdateSeatAsync(int eventId, int seatId, UpdateSeatDto dto)
    {
        var seat = await _seatRepo.GetByIdAsync(seatId) ?? throw new ServiceException("Seat not found.", 404);
        if (seat.EventId != eventId)
            throw new ServiceException("Seat does not belong to this event.", 400);

        seat.SeatType = string.IsNullOrWhiteSpace(dto.SeatType) ? seat.SeatType : dto.SeatType;
        seat.PriceOverride = dto.PriceOverride;
        await _seatRepo.UpdateAsync(seat);
    }

    public async Task DeleteSeatAsync(int eventId, int seatId)
    {
        var seat = await _seatRepo.GetByIdAsync(seatId) ?? throw new ServiceException("Seat not found.", 404);
        if (seat.EventId != eventId)
            throw new ServiceException("Seat does not belong to this event.", 400);

        // Rule: a seat cannot be deleted once it has an active booking.
        var hasBooking = await _seatRepo.HasActiveBookingAsync(seatId);
        if (hasBooking || seat.Status == "Booked")
            throw new ServiceException("Cannot remove a seat that has an active booking.", 409);

        await _seatRepo.DeleteAsync(seatId);
    }

    private static SeatResponseDto ToDto(Seat s) => new SeatResponseDto
    {
        SeatId = s.SeatId,
        RowLabel = s.RowLabel,
        SeatNumber = s.SeatNumber,
        SeatCode = s.SeatCode,
        SeatType = s.SeatType,
        PriceOverride = s.PriceOverride,
        Status = s.Status
    };
}
