using EventParkingSystem.Data;
using EventParkingSystem.Models;
using Microsoft.Data.SqlClient;

namespace EventParkingSystem.Repositories;

public interface IVenueRepository
{
    Task<List<Venue>> GetAllAsync();
    Task<Venue?> GetByIdAsync(int venueId);
    Task<int> CreateAsync(Venue venue);
    Task UpdateAsync(Venue venue);
    Task DeleteAsync(int venueId);
    Task<int> CountUpcomingEventsAsync(int venueId);
    Task<bool> IsAvailableAsync(int venueId, DateTime date, TimeSpan start, TimeSpan end, int? excludeEventId);

    // Categories
    Task<List<EventCategory>> GetAllCategoriesAsync();
    Task<EventCategory?> GetCategoryByIdAsync(int categoryId);
    Task<int> CreateCategoryAsync(string name);
    Task UpdateCategoryAsync(int categoryId, string name);
    Task DeleteCategoryAsync(int categoryId);
    Task<int> CountEventsUsingCategoryAsync(int categoryId);
}

public class VenueRepository : IVenueRepository
{
    private readonly IDbConnectionFactory _db;
    public VenueRepository(IDbConnectionFactory db) => _db = db;

    private static Venue MapVenue(SqlDataReader r) => new Venue
    {
        VenueId = r.GetInt32(r.GetOrdinal("VenueId")),
        Name = r.GetString(r.GetOrdinal("Name")),
        Address = r.GetString(r.GetOrdinal("Address")),
        Capacity = r.GetInt32(r.GetOrdinal("Capacity")),
        CreatedAt = r.GetDateTime(r.GetOrdinal("CreatedAt")),
        UpdatedAt = r.GetDateTime(r.GetOrdinal("UpdatedAt"))
    };

    public async Task<List<Venue>> GetAllAsync()
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM Venues ORDER BY Name", conn);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<Venue>();
        while (await r.ReadAsync()) list.Add(MapVenue(r));
        return list;
    }

    public async Task<Venue?> GetByIdAsync(int venueId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM Venues WHERE VenueId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", venueId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? MapVenue(r) : null;
    }

    public async Task<int> CreateAsync(Venue venue)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            INSERT INTO Venues (Name, Address, Capacity, CreatedAt, UpdatedAt)
            OUTPUT INSERTED.VenueId
            VALUES (@Name, @Address, @Capacity, SYSUTCDATETIME(), SYSUTCDATETIME())";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Name", venue.Name);
        cmd.Parameters.AddWithValue("@Address", venue.Address);
        cmd.Parameters.AddWithValue("@Capacity", venue.Capacity);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task UpdateAsync(Venue venue)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"UPDATE Venues SET Name=@Name, Address=@Address, Capacity=@Capacity, UpdatedAt=SYSUTCDATETIME()
                              WHERE VenueId=@Id";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Name", venue.Name);
        cmd.Parameters.AddWithValue("@Address", venue.Address);
        cmd.Parameters.AddWithValue("@Capacity", venue.Capacity);
        cmd.Parameters.AddWithValue("@Id", venue.VenueId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(int venueId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("DELETE FROM Venues WHERE VenueId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", venueId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> CountUpcomingEventsAsync(int venueId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"SELECT COUNT(*) FROM Events
                              WHERE VenueId = @Id AND EventDate >= CAST(SYSUTCDATETIME() AS DATE)";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", venueId);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<bool> IsAvailableAsync(int venueId, DateTime date, TimeSpan start, TimeSpan end, int? excludeEventId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT COUNT(*) FROM Events
            WHERE VenueId = @VenueId
              AND EventDate = @Date
              AND (@ExcludeEventId IS NULL OR EventId <> @ExcludeEventId)
              AND StartTime < @EndTime
              AND EndTime > @StartTime";  // overlap condition
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@VenueId", venueId);
        cmd.Parameters.AddWithValue("@Date", date.Date);
        cmd.Parameters.AddWithValue("@ExcludeEventId", (object?)excludeEventId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@StartTime", start);
        cmd.Parameters.AddWithValue("@EndTime", end);
        await conn.OpenAsync();
        var overlapCount = (int)(await cmd.ExecuteScalarAsync())!;
        return overlapCount == 0;
    }

    private static EventCategory MapCategory(SqlDataReader r) => new EventCategory
    {
        CategoryId = r.GetInt32(r.GetOrdinal("CategoryId")),
        Name = r.GetString(r.GetOrdinal("Name")),
        CreatedAt = r.GetDateTime(r.GetOrdinal("CreatedAt"))
    };

    public async Task<List<EventCategory>> GetAllCategoriesAsync()
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM EventCategories ORDER BY Name", conn);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<EventCategory>();
        while (await r.ReadAsync()) list.Add(MapCategory(r));
        return list;
    }

    public async Task<EventCategory?> GetCategoryByIdAsync(int categoryId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM EventCategories WHERE CategoryId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", categoryId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? MapCategory(r) : null;
    }

    public async Task<int> CreateCategoryAsync(string name)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"INSERT INTO EventCategories (Name, CreatedAt) OUTPUT INSERTED.CategoryId
                              VALUES (@Name, SYSUTCDATETIME())";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Name", name);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task UpdateCategoryAsync(int categoryId, string name)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("UPDATE EventCategories SET Name = @Name WHERE CategoryId = @Id", conn);
        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@Id", categoryId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteCategoryAsync(int categoryId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("DELETE FROM EventCategories WHERE CategoryId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", categoryId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> CountEventsUsingCategoryAsync(int categoryId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT COUNT(*) FROM Events WHERE CategoryId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", categoryId);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }
}
