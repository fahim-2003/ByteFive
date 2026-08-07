using EventParkingSystem.Data;
using Microsoft.Data.SqlClient;

namespace EventParkingSystem.Repositories;

public class AdminDashboardCounts
{
    public int TotalEvents { get; set; }
    public int TotalBookings { get; set; }
    public int AvailableSeats { get; set; }
    public int OccupiedParkingSlots { get; set; }
    public decimal TotalRevenue { get; set; }
    public int TotalCustomers { get; set; }
}

public interface IDashboardRepository
{
    Task<AdminDashboardCounts> GetAdminCountsAsync();
}

public class DashboardRepository : IDashboardRepository
{
    private readonly IDbConnectionFactory _db;
    public DashboardRepository(IDbConnectionFactory db) => _db = db;

    public async Task<AdminDashboardCounts> GetAdminCountsAsync()
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT
                (SELECT COUNT(*) FROM Events) AS TotalEvents,
                (SELECT COUNT(*) FROM Bookings) AS TotalBookings,
                (SELECT COUNT(*) FROM Seats WHERE Status = 'Available') AS AvailableSeats,
                (SELECT COUNT(*) FROM ParkingSlots WHERE Status = 'Reserved') AS OccupiedParkingSlots,
                (SELECT ISNULL(SUM(Amount), 0) FROM Payments WHERE Status = 'Completed') AS TotalRevenue,
                (SELECT COUNT(*) FROM Customers) AS TotalCustomers";
        using var cmd = new SqlCommand(sql, conn);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        if (await r.ReadAsync())
        {
            return new AdminDashboardCounts
            {
                TotalEvents = r.GetInt32(0),
                TotalBookings = r.GetInt32(1),
                AvailableSeats = r.GetInt32(2),
                OccupiedParkingSlots = r.GetInt32(3),
                TotalRevenue = r.GetDecimal(4),
                TotalCustomers = r.GetInt32(5)
            };
        }
        return new AdminDashboardCounts();
    }
}
