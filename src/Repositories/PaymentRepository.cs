using EventParkingSystem.Data;
using EventParkingSystem.Models;
using Microsoft.Data.SqlClient;

namespace EventParkingSystem.Repositories;

public interface IPaymentRepository
{
    Task<Payment?> GetByBookingIdAsync(int bookingId);
    Task<int> CreateAsync(int bookingId, decimal amount);
    Task<List<Payment>> GetByCustomerIdAsync(int customerId);
    Task<Payment?> GetByIdAsync(int paymentId);
}

public class PaymentRepository : IPaymentRepository
{
    private readonly IDbConnectionFactory _db;
    public PaymentRepository(IDbConnectionFactory db) => _db = db;

    private static Payment Map(SqlDataReader r) => new Payment
    {
        PaymentId = r.GetInt32(r.GetOrdinal("PaymentId")),
        BookingId = r.GetInt32(r.GetOrdinal("BookingId")),
        Amount = r.GetDecimal(r.GetOrdinal("Amount")),
        Status = r.GetString(r.GetOrdinal("Status")),
        PaidAt = r.GetDateTime(r.GetOrdinal("PaidAt"))
    };

    public async Task<Payment?> GetByBookingIdAsync(int bookingId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM Payments WHERE BookingId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", bookingId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<int> CreateAsync(int bookingId, decimal amount)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            INSERT INTO Payments (BookingId, Amount, Status, PaidAt)
            OUTPUT INSERTED.PaymentId
            VALUES (@BookingId, @Amount, 'Completed', SYSUTCDATETIME())";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@BookingId", bookingId);
        cmd.Parameters.AddWithValue("@Amount", amount);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<List<Payment>> GetByCustomerIdAsync(int customerId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT p.* FROM Payments p JOIN Bookings b ON b.BookingId = p.BookingId
            WHERE b.CustomerId = @Id ORDER BY p.PaidAt DESC";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<Payment>();
        while (await r.ReadAsync()) list.Add(Map(r));
        return list;
    }

    public async Task<Payment?> GetByIdAsync(int paymentId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM Payments WHERE PaymentId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", paymentId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }
}
