using EventParkingSystem.Data;
using EventParkingSystem.DTOs;
using EventParkingSystem.Models;
using Microsoft.Data.SqlClient;

namespace EventParkingSystem.Repositories;

public interface IEventRepository
{
    Task<List<EventItem>> GetAllAsync(EventFilterDto filter);
    Task<EventItem?> GetByIdAsync(int eventId);
    Task<int> CreateAsync(EventItem ev);
    Task UpdateAsync(EventItem ev);
    Task DeleteAsync(int eventId);
    Task<int> CountBookedSeatsAsync(int eventId);
    Task<int> CountActiveBookingsAsync(int eventId);
}

public class EventRepository : IEventRepository
{
    private readonly IDbConnectionFactory _db;
    public EventRepository(IDbConnectionFactory db) => _db = db;

    private static EventItem Map(SqlDataReader r) => new EventItem
    {
        EventId = r.GetInt32(r.GetOrdinal("EventId")),
        Name = r.GetString(r.GetOrdinal("Name")),
        VenueId = r.GetInt32(r.GetOrdinal("VenueId")),
        CategoryId = r.GetInt32(r.GetOrdinal("CategoryId")),
        EventDate = r.GetDateTime(r.GetOrdinal("EventDate")),
        StartTime = r.GetTimeSpan(r.GetOrdinal("StartTime")),
        EndTime = r.GetTimeSpan(r.GetOrdinal("EndTime")),
        TicketPrice = r.GetDecimal(r.GetOrdinal("TicketPrice")),
        ParkingFee = r.GetDecimal(r.GetOrdinal("ParkingFee")),
        Capacity = r.GetInt32(r.GetOrdinal("Capacity")),
        CreatedAt = r.GetDateTime(r.GetOrdinal("CreatedAt")),
        UpdatedAt = r.GetDateTime(r.GetOrdinal("UpdatedAt")),
        VenueName = r["VenueName"] as string,
        CategoryName = r["CategoryName"] as string
    };

    public async Task<List<EventItem>> GetAllAsync(EventFilterDto filter)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT e.*, v.Name AS VenueName, c.Name AS CategoryName
            FROM Events e
            JOIN Venues v ON v.VenueId = e.VenueId
            JOIN EventCategories c ON c.CategoryId = e.CategoryId
            WHERE (@Name IS NULL OR e.Name LIKE '%' + @Name + '%')
              AND (@Date IS NULL OR e.EventDate = @Date)
              AND (@VenueId IS NULL OR e.VenueId = @VenueId)
              AND (@CategoryId IS NULL OR e.CategoryId = @CategoryId)
            ORDER BY e.EventDate, e.StartTime";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Name", (object?)filter.Name ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Date", (object?)filter.Date?.Date ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@VenueId", (object?)filter.VenueId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CategoryId", (object?)filter.CategoryId ?? DBNull.Value);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<EventItem>();
        while (await r.ReadAsync()) list.Add(Map(r));
        return list;
    }

    public async Task<EventItem?> GetByIdAsync(int eventId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT e.*, v.Name AS VenueName, c.Name AS CategoryName
            FROM Events e
            JOIN Venues v ON v.VenueId = e.VenueId
            JOIN EventCategories c ON c.CategoryId = e.CategoryId
            WHERE e.EventId = @Id";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", eventId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<int> CreateAsync(EventItem ev)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            INSERT INTO Events (Name, VenueId, CategoryId, EventDate, StartTime, EndTime, TicketPrice, ParkingFee, Capacity, CreatedAt, UpdatedAt)
            OUTPUT INSERTED.EventId
            VALUES (@Name, @VenueId, @CategoryId, @EventDate, @StartTime, @EndTime, @TicketPrice, @ParkingFee, @Capacity, SYSUTCDATETIME(), SYSUTCDATETIME())";
        using var cmd = new SqlCommand(sql, conn);
        AddEventParams(cmd, ev);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task UpdateAsync(EventItem ev)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            UPDATE Events SET
                Name=@Name, VenueId=@VenueId, CategoryId=@CategoryId, EventDate=@EventDate,
                StartTime=@StartTime, EndTime=@EndTime, TicketPrice=@TicketPrice,
                ParkingFee=@ParkingFee, Capacity=@Capacity, UpdatedAt=SYSUTCDATETIME()
            WHERE EventId=@EventId";
        using var cmd = new SqlCommand(sql, conn);
        AddEventParams(cmd, ev);
        cmd.Parameters.AddWithValue("@EventId", ev.EventId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    private static void AddEventParams(SqlCommand cmd, EventItem ev)
    {
        cmd.Parameters.AddWithValue("@Name", ev.Name);
        cmd.Parameters.AddWithValue("@VenueId", ev.VenueId);
        cmd.Parameters.AddWithValue("@CategoryId", ev.CategoryId);
        cmd.Parameters.AddWithValue("@EventDate", ev.EventDate.Date);
        cmd.Parameters.AddWithValue("@StartTime", ev.StartTime);
        cmd.Parameters.AddWithValue("@EndTime", ev.EndTime);
        cmd.Parameters.AddWithValue("@TicketPrice", ev.TicketPrice);
        cmd.Parameters.AddWithValue("@ParkingFee", ev.ParkingFee);
        cmd.Parameters.AddWithValue("@Capacity", ev.Capacity);
    }

    public async Task DeleteAsync(int eventId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("DELETE FROM Events WHERE EventId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", eventId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> CountBookedSeatsAsync(int eventId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"SELECT COUNT(*) FROM Seats WHERE EventId = @Id AND Status = 'Booked'";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", eventId);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<int> CountActiveBookingsAsync(int eventId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"SELECT COUNT(*) FROM Bookings WHERE EventId = @Id AND Status IN ('Pending','Confirmed')";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", eventId);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }
}
