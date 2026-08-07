using EventParkingSystem.Data;
using EventParkingSystem.Models;
using Microsoft.Data.SqlClient;

namespace EventParkingSystem.Repositories;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(int customerId);
    Task<Customer?> GetByEmailAsync(string email);
    Task<int> CreateAsync(Customer customer);
    Task UpdateProfileAsync(int customerId, string fullName, string? phoneNumber);
    Task<List<Customer>> SearchAsync(string? search);
    Task SetStatusAsync(int customerId, string status);
    Task<int> CountActiveFutureBookingsAsync(int customerId);
    Task<(int total, int upcoming)> GetBookingCountsAsync(int customerId);

    // Auth / Module 9
    Task SetEmailVerificationTokenAsync(int customerId, string hashedToken, DateTime expiresAt);
    Task<Customer?> GetByEmailVerificationTokenAsync(string hashedToken);
    Task MarkEmailVerifiedAsync(int customerId);
    Task SetPasswordResetTokenAsync(int customerId, string hashedToken, DateTime expiresAt);
    Task<Customer?> GetByPasswordResetTokenAsync(string hashedToken);
    Task ResetPasswordAsync(int customerId, string newPasswordHash);
}

public class CustomerRepository : ICustomerRepository
{
    private readonly IDbConnectionFactory _db;
    public CustomerRepository(IDbConnectionFactory db) => _db = db;

    private static Customer Map(SqlDataReader r) => new Customer
    {
        CustomerId = r.GetInt32(r.GetOrdinal("CustomerId")),
        FullName = r.GetString(r.GetOrdinal("FullName")),
        Email = r.GetString(r.GetOrdinal("Email")),
        PhoneNumber = r["PhoneNumber"] as string,
        PasswordHash = r.GetString(r.GetOrdinal("PasswordHash")),
        Status = r.GetString(r.GetOrdinal("Status")),
        EmailVerified = r.GetBoolean(r.GetOrdinal("EmailVerified")),
        EmailVerificationToken = r["EmailVerificationToken"] as string,
        EmailVerificationTokenExpiresAt = r["EmailVerificationTokenExpiresAt"] as DateTime?,
        PasswordResetToken = r["PasswordResetToken"] as string,
        PasswordResetTokenExpiresAt = r["PasswordResetTokenExpiresAt"] as DateTime?,
        Role = r.GetString(r.GetOrdinal("Role")),
        CreatedAt = r.GetDateTime(r.GetOrdinal("CreatedAt")),
        UpdatedAt = r.GetDateTime(r.GetOrdinal("UpdatedAt"))
    };

    public async Task<Customer?> GetByIdAsync(int customerId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM Customers WHERE CustomerId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<Customer?> GetByEmailAsync(string email)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM Customers WHERE Email = @Email", conn);
        cmd.Parameters.AddWithValue("@Email", email);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<int> CreateAsync(Customer c)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            INSERT INTO Customers
                (FullName, Email, PhoneNumber, PasswordHash, Status, EmailVerified,
                 EmailVerificationToken, EmailVerificationTokenExpiresAt, Role, CreatedAt, UpdatedAt)
            OUTPUT INSERTED.CustomerId
            VALUES
                (@FullName, @Email, @PhoneNumber, @PasswordHash, @Status, @EmailVerified,
                 @EmailVerificationToken, @EmailVerificationTokenExpiresAt, @Role, SYSUTCDATETIME(), SYSUTCDATETIME())";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@FullName", c.FullName);
        cmd.Parameters.AddWithValue("@Email", c.Email);
        cmd.Parameters.AddWithValue("@PhoneNumber", (object?)c.PhoneNumber ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@PasswordHash", c.PasswordHash);
        cmd.Parameters.AddWithValue("@Status", c.Status);
        cmd.Parameters.AddWithValue("@EmailVerified", c.EmailVerified);
        cmd.Parameters.AddWithValue("@EmailVerificationToken", (object?)c.EmailVerificationToken ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@EmailVerificationTokenExpiresAt", (object?)c.EmailVerificationTokenExpiresAt ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Role", c.Role);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task UpdateProfileAsync(int customerId, string fullName, string? phoneNumber)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"UPDATE Customers
                              SET FullName = @FullName, PhoneNumber = @PhoneNumber, UpdatedAt = SYSUTCDATETIME()
                              WHERE CustomerId = @Id";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@FullName", fullName);
        cmd.Parameters.AddWithValue("@PhoneNumber", (object?)phoneNumber ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<Customer>> SearchAsync(string? search)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT * FROM Customers
            WHERE (@Search IS NULL OR FullName LIKE '%' + @Search + '%' OR Email LIKE '%' + @Search + '%')
            ORDER BY CreatedAt DESC";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Search", (object?)search ?? DBNull.Value);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<Customer>();
        while (await r.ReadAsync()) list.Add(Map(r));
        return list;
    }

    public async Task SetStatusAsync(int customerId, string status)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand(
            "UPDATE Customers SET Status = @Status, UpdatedAt = SYSUTCDATETIME() WHERE CustomerId = @Id", conn);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> CountActiveFutureBookingsAsync(int customerId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT COUNT(*) FROM Bookings b
            JOIN Events e ON e.EventId = b.EventId
            WHERE b.CustomerId = @Id
              AND b.Status IN ('Pending','Confirmed')
              AND e.EventDate >= CAST(SYSUTCDATETIME() AS DATE)";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<(int total, int upcoming)> GetBookingCountsAsync(int customerId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT
                (SELECT COUNT(*) FROM Bookings WHERE CustomerId = @Id) AS Total,
                (SELECT COUNT(*) FROM Bookings b JOIN Events e ON e.EventId = b.EventId
                   WHERE b.CustomerId = @Id AND b.Status IN ('Pending','Confirmed')
                     AND e.EventDate >= CAST(SYSUTCDATETIME() AS DATE)) AS Upcoming";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        if (await r.ReadAsync())
            return (r.GetInt32(0), r.GetInt32(1));
        return (0, 0);
    }

    public async Task SetEmailVerificationTokenAsync(int customerId, string hashedToken, DateTime expiresAt)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"UPDATE Customers
                              SET EmailVerificationToken = @Token, EmailVerificationTokenExpiresAt = @Exp, UpdatedAt = SYSUTCDATETIME()
                              WHERE CustomerId = @Id";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Token", hashedToken);
        cmd.Parameters.AddWithValue("@Exp", expiresAt);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<Customer?> GetByEmailVerificationTokenAsync(string hashedToken)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand(
            "SELECT * FROM Customers WHERE EmailVerificationToken = @Token", conn);
        cmd.Parameters.AddWithValue("@Token", hashedToken);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task MarkEmailVerifiedAsync(int customerId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"UPDATE Customers
                              SET EmailVerified = 1, EmailVerificationToken = NULL, EmailVerificationTokenExpiresAt = NULL,
                                  UpdatedAt = SYSUTCDATETIME()
                              WHERE CustomerId = @Id";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task SetPasswordResetTokenAsync(int customerId, string hashedToken, DateTime expiresAt)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"UPDATE Customers
                              SET PasswordResetToken = @Token, PasswordResetTokenExpiresAt = @Exp, UpdatedAt = SYSUTCDATETIME()
                              WHERE CustomerId = @Id";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Token", hashedToken);
        cmd.Parameters.AddWithValue("@Exp", expiresAt);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<Customer?> GetByPasswordResetTokenAsync(string hashedToken)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand(
            "SELECT * FROM Customers WHERE PasswordResetToken = @Token", conn);
        cmd.Parameters.AddWithValue("@Token", hashedToken);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task ResetPasswordAsync(int customerId, string newPasswordHash)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"UPDATE Customers
                              SET PasswordHash = @Hash, PasswordResetToken = NULL, PasswordResetTokenExpiresAt = NULL,
                                  UpdatedAt = SYSUTCDATETIME()
                              WHERE CustomerId = @Id";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Hash", newPasswordHash);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }
}
