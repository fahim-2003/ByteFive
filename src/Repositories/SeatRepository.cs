using EventParkingSystem.Data;
using EventParkingSystem.Models;
using Microsoft.Data.SqlClient;

namespace EventParkingSystem.Repositories;

public interface ISeatRepository
{
    Task<List<Seat>> GetByEventIdAsync(int eventId);
    Task<Seat?> GetByIdAsync(int seatId);
    Task<int> CountByEventIdAsync(int eventId);
    Task BulkInsertAsync(int eventId, List<Seat> seats);
    Task DeleteAllForEventAsync(int eventId);
    Task UpdateAsync(Seat seat);
    Task DeleteAsync(int seatId);
    Task<bool> HasActiveBookingAsync(int seatId);
}

public class SeatRepository : ISeatRepository
{
    private readonly IDbConnectionFactory _db;
    public SeatRepository(IDbConnectionFactory db) => _db = db;

    private static Seat Map(SqlDataReader r) => new Seat
    {
        SeatId = r.GetInt32(r.GetOrdinal("SeatId")),
        EventId = r.GetInt32(r.GetOrdinal("EventId")),
        RowLabel = r.GetString(r.GetOrdinal("RowLabel")),
        SeatNumber = r.GetInt32(r.GetOrdinal("SeatNumber")),
        SeatCode = r.GetString(r.GetOrdinal("SeatCode")),
        SeatType = r.GetString(r.GetOrdinal("SeatType")),
        PriceOverride = r["PriceOverride"] as decimal?,
        Status = r.GetString(r.GetOrdinal("Status"))
    };

    public async Task<List<Seat>> GetByEventIdAsync(int eventId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand(
            "SELECT * FROM Seats WHERE EventId = @EventId ORDER BY RowLabel, SeatNumber", conn);
        cmd.Parameters.AddWithValue("@EventId", eventId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<Seat>();
        while (await r.ReadAsync()) list.Add(Map(r));
        return list;
    }

    public async Task<Seat?> GetByIdAsync(int seatId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM Seats WHERE SeatId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", seatId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<int> CountByEventIdAsync(int eventId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT COUNT(*) FROM Seats WHERE EventId = @EventId", conn);
        cmd.Parameters.AddWithValue("@EventId", eventId);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task BulkInsertAsync(int eventId, List<Seat> seats)
    {
        using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = @"
                INSERT INTO Seats (EventId, RowLabel, SeatNumber, SeatCode, SeatType, PriceOverride, Status)
                VALUES (@EventId, @RowLabel, @SeatNumber, @SeatCode, @SeatType, @PriceOverride, 'Available')";
            foreach (var seat in seats)
            {
                using var cmd = new SqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("@EventId", eventId);
                cmd.Parameters.AddWithValue("@RowLabel", seat.RowLabel);
                cmd.Parameters.AddWithValue("@SeatNumber", seat.SeatNumber);
                cmd.Parameters.AddWithValue("@SeatCode", seat.SeatCode);
                cmd.Parameters.AddWithValue("@SeatType", seat.SeatType);
                cmd.Parameters.AddWithValue("@PriceOverride", (object?)seat.PriceOverride ?? DBNull.Value);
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

    public async Task DeleteAllForEventAsync(int eventId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("DELETE FROM Seats WHERE EventId = @EventId", conn);
        cmd.Parameters.AddWithValue("@EventId", eventId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateAsync(Seat seat)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"UPDATE Seats SET SeatType=@SeatType, PriceOverride=@PriceOverride WHERE SeatId=@Id";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@SeatType", seat.SeatType);
        cmd.Parameters.AddWithValue("@PriceOverride", (object?)seat.PriceOverride ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Id", seat.SeatId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(int seatId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("DELETE FROM Seats WHERE SeatId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", seatId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> HasActiveBookingAsync(int seatId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT COUNT(*) FROM BookingSeats bs
            JOIN Bookings b ON b.BookingId = bs.BookingId
            WHERE bs.SeatId = @Id AND b.Status IN ('Pending','Confirmed')";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", seatId);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())! > 0;
    }
}
