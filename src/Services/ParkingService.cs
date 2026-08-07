using EventParkingSystem.DTOs;
using EventParkingSystem.Models;
using EventParkingSystem.Repositories;

namespace EventParkingSystem.Services;

public interface IParkingService
{
    Task<List<ParkingSlotResponseDto>> GetLayoutAsync(int eventId);
    Task GenerateLayoutAsync(int eventId, GenerateParkingLayoutDto dto);
    Task DeleteSlotAsync(int eventId, int slotId);
}

public class ParkingService : IParkingService
{
    private readonly IParkingSlotRepository _slotRepo;
    private readonly IEventRepository _eventRepo;

    public ParkingService(IParkingSlotRepository slotRepo, IEventRepository eventRepo)
    {
        _slotRepo = slotRepo;
        _eventRepo = eventRepo;
    }

    public async Task<List<ParkingSlotResponseDto>> GetLayoutAsync(int eventId)
    {
        _ = await _eventRepo.GetByIdAsync(eventId) ?? throw new ServiceException("Event not found.", 404);
        var slots = await _slotRepo.GetByEventIdAsync(eventId);
        return slots.Select(ToDto).ToList();
    }

    public async Task GenerateLayoutAsync(int eventId, GenerateParkingLayoutDto dto)
    {
        _ = await _eventRepo.GetByIdAsync(eventId) ?? throw new ServiceException("Event not found.", 404);

        var existingCount = await _slotRepo.CountByEventIdAsync(eventId);
        if (existingCount > 0)
            throw new ServiceException("Parking layout already exists for this event. Delete individual slots to modify it.", 409);

        if (dto.Zones == null || dto.Zones.Count == 0)
            throw new ServiceException("At least one zone configuration is required.");

        var slots = new List<ParkingSlot>();
        foreach (var zone in dto.Zones)
        {
            if (zone.SlotCount <= 0)
                throw new ServiceException("Each zone needs a positive SlotCount.");

            var zoneLabel = string.IsNullOrWhiteSpace(zone.Zone) ? "P" : zone.Zone.Trim().ToUpperInvariant();
            for (int i = 1; i <= zone.SlotCount; i++)
            {
                slots.Add(new ParkingSlot
                {
                    Zone = zoneLabel,
                    SlotNumber = $"{zoneLabel}-{i:D3}"
                });
            }
        }

        await _slotRepo.BulkInsertAsync(eventId, slots);
    }

    public async Task DeleteSlotAsync(int eventId, int slotId)
    {
        var slot = await _slotRepo.GetByIdAsync(slotId) ?? throw new ServiceException("Parking slot not found.", 404);
        if (slot.EventId != eventId)
            throw new ServiceException("Slot does not belong to this event.", 400);

        // Rule: a parking slot cannot be deleted once it has an active reservation.
        var hasReservation = await _slotRepo.HasActiveReservationAsync(slotId);
        if (hasReservation || slot.Status == "Reserved")
            throw new ServiceException("Cannot remove a slot that has an active reservation.", 409);

        await _slotRepo.DeleteAsync(slotId);
    }

    private static ParkingSlotResponseDto ToDto(ParkingSlot s) => new ParkingSlotResponseDto
    {
        ParkingSlotId = s.ParkingSlotId,
        Zone = s.Zone,
        SlotNumber = s.SlotNumber,
        Status = s.Status
    };
}
