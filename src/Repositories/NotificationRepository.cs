using EventParkingSystem.Data;
using EventParkingSystem.Models;
using Microsoft.Data.SqlClient;

namespace EventParkingSystem.Repositories;

public interface INotificationRepository
{
    Task<int> CreateAsync(int customerId, string title, string message, string type);
    Task<List<Notification>> GetByCustomerIdAsync(int customerId);
    Task MarkAsReadAsync(int notificationId, int customerId);
    Task<int> CountUnreadAsync(int customerId);
}

public class NotificationRepository : INotificationRepository
{
    private readonly IDbConnectionFactory _db;
    public NotificationRepository(IDbConnectionFactory db) => _db = db;

    public async Task<int> CreateAsync(int customerId, string title, string message, string type)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            INSERT INTO Notifications (CustomerId, Title, Message, Type, IsRead, CreatedAt)
            OUTPUT INSERTED.NotificationId
            VALUES (@CustomerId, @Title, @Message, @Type, 0, SYSUTCDATETIME())";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);
        cmd.Parameters.AddWithValue("@Title", title);
        cmd.Parameters.AddWithValue("@Message", message);
        cmd.Parameters.AddWithValue("@Type", type);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<List<Notification>> GetByCustomerIdAsync(int customerId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand(
            "SELECT * FROM Notifications WHERE CustomerId = @Id ORDER BY CreatedAt DESC", conn);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<Notification>();
        while (await r.ReadAsync())
        {
            list.Add(new Notification
            {
                NotificationId = r.GetInt32(r.GetOrdinal("NotificationId")),
                CustomerId = r.GetInt32(r.GetOrdinal("CustomerId")),
                Title = r.GetString(r.GetOrdinal("Title")),
                Message = r.GetString(r.GetOrdinal("Message")),
                Type = r.GetString(r.GetOrdinal("Type")),
                IsRead = r.GetBoolean(r.GetOrdinal("IsRead")),
                CreatedAt = r.GetDateTime(r.GetOrdinal("CreatedAt"))
            });
        }
        return list;
    }

    public async Task MarkAsReadAsync(int notificationId, int customerId)
    {
        using var conn = _db.CreateConnection();
        // customerId included in WHERE so a customer can only ever mark their own notifications as read.
        using var cmd = new SqlCommand(
            "UPDATE Notifications SET IsRead = 1 WHERE NotificationId = @Id AND CustomerId = @CustomerId", conn);
        cmd.Parameters.AddWithValue("@Id", notificationId);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> CountUnreadAsync(int customerId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand(
            "SELECT COUNT(*) FROM Notifications WHERE CustomerId = @Id AND IsRead = 0", conn);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }
}
