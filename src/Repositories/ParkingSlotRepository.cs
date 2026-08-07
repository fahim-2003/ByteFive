using EventParkingSystem.Data;
using EventParkingSystem.Models;
using Microsoft.Data.SqlClient;

namespace EventParkingSystem.Repositories;

public interface IParkingSlotRepository
{
    Task<List<ParkingSlot>> GetByEventIdAsync(int eventId);
    Task<ParkingSlot?> GetByIdAsync(int slotId);
    Task<int> CountByEventIdAsync(int eventId);
    Task BulkInsertAsync(int eventId, List<ParkingSlot> slots);
    Task DeleteAsync(int slotId);
    Task<bool> HasActiveReservationAsync(int slotId);
}

public class ParkingSlotRepository : IParkingSlotRepository
{
    private readonly IDbConnectionFactory _db;
    public ParkingSlotRepository(IDbConnectionFactory db) => _db = db;

    private static ParkingSlot Map(SqlDataReader r) => new ParkingSlot
    {
        ParkingSlotId = r.GetInt32(r.GetOrdinal("ParkingSlotId")),
        EventId = r.GetInt32(r.GetOrdinal("EventId")),
        Zone = r["Zone"] as string,
        SlotNumber = r.GetString(r.GetOrdinal("SlotNumber")),
        Status = r.GetString(r.GetOrdinal("Status"))
    };

    public async Task<List<ParkingSlot>> GetByEventIdAsync(int eventId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand(
            "SELECT * FROM ParkingSlots WHERE EventId = @EventId ORDER BY Zone, SlotNumber", conn);
        cmd.Parameters.AddWithValue("@EventId", eventId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<ParkingSlot>();
        while (await r.ReadAsync()) list.Add(Map(r));
        return list;
    }

    public async Task<ParkingSlot?> GetByIdAsync(int slotId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM ParkingSlots WHERE ParkingSlotId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", slotId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<int> CountByEventIdAsync(int eventId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT COUNT(*) FROM ParkingSlots WHERE EventId = @EventId", conn);
        cmd.Parameters.AddWithValue("@EventId", eventId);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task BulkInsertAsync(int eventId, List<ParkingSlot> slots)
    {
        using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = @"
                INSERT INTO ParkingSlots (EventId, Zone, SlotNumber, Status)
                VALUES (@EventId, @Zone, @SlotNumber, 'Available')";
            foreach (var slot in slots)
            {
                using var cmd = new SqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("@EventId", eventId);
                cmd.Parameters.AddWithValue("@Zone", (object?)slot.Zone ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@SlotNumber", slot.SlotNumber);
                await cmd.ExecuteNonQueryAsync();
            }
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteAsync(int slotId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("DELETE FROM ParkingSlots WHERE ParkingSlotId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", slotId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> HasActiveReservationAsync(int slotId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT COUNT(*) FROM ParkingReservations pr
            JOIN Bookings b ON b.BookingId = pr.BookingId
            WHERE pr.ParkingSlotId = @Id AND b.Status IN ('Pending','Confirmed')";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", slotId);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())! > 0;
    }
}
