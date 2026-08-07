using EventParkingSystem.Data;
using EventParkingSystem.Models;
using Microsoft.Data.SqlClient;

namespace EventParkingSystem.Repositories;

public class BookingCreationResult
{
    public int BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
}

public class ExpiredBookingInfo
{
    public int BookingId { get; set; }
    public int CustomerId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
}

public interface IBookingRepository
{
    Task<BookingCreationResult> CreateWithHoldAsync(
        int customerId, int eventId, List<int> seatIds, int? parkingSlotId, int holdMinutes);

    Task<Booking?> GetByIdAsync(int bookingId);
    Task<List<Booking>> GetByCustomerIdAsync(int customerId);
    Task<List<Booking>> GetByEventIdAsync(int eventId);
    Task<List<string>> GetSeatCodesAsync(int bookingId);
    Task<string?> GetParkingSlotNumberAsync(int bookingId);
    Task<string?> GetEventNameAsync(int eventId);

    Task CancelAsync(int bookingId);
    Task<List<ExpiredBookingInfo>> ExpirePendingBookingsAsync();
    Task ConfirmAfterPaymentAsync(int bookingId);
}

public class BookingRepository : IBookingRepository
{
    private readonly IDbConnectionFactory _db;
    public BookingRepository(IDbConnectionFactory db) => _db = db;

    public async Task<BookingCreationResult> CreateWithHoldAsync(
        int customerId, int eventId, List<int> seatIds, int? parkingSlotId, int holdMinutes)
    {
        using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();
        try
        {
            // Lock and verify all requested seats are Available (row locks prevent a concurrent double-booking).
            var seatIdList = string.Join(",", seatIds);
            decimal ticketPrice;
            using (var evCmd = new SqlCommand("SELECT TicketPrice, ParkingFee FROM Events WITH (UPDLOCK) WHERE EventId = @EventId", conn, tx))
            {
                evCmd.Parameters.AddWithValue("@EventId", eventId);
                using var r = await evCmd.ExecuteReaderAsync();
                if (!await r.ReadAsync()) throw new InvalidOperationException("Event not found.");
                ticketPrice = r.GetDecimal(0);
            }

            decimal parkingFee = 0;
            using (var feeCmd = new SqlCommand("SELECT ParkingFee FROM Events WHERE EventId = @EventId", conn, tx))
            {
                feeCmd.Parameters.AddWithValue("@EventId", eventId);
                var result = await feeCmd.ExecuteScalarAsync();
                parkingFee = result != null ? (decimal)result : 0;
            }

            var seatPrices = new Dictionary<int, decimal>();
            using (var seatCmd = new SqlCommand(
                $"SELECT SeatId, Status, PriceOverride FROM Seats WITH (UPDLOCK, ROWLOCK) WHERE SeatId IN ({seatIdList}) AND EventId = @EventId", conn, tx))
            {
                seatCmd.Parameters.AddWithValue("@EventId", eventId);
                using var r = await seatCmd.ExecuteReaderAsync();
                var foundIds = new HashSet<int>();
                while (await r.ReadAsync())
                {
                    var seatId = r.GetInt32(0);
                    var status = r.GetString(1);
                    var priceOverride = r["PriceOverride"] as decimal?;
                    foundIds.Add(seatId);
                    if (status != "Available")
                        throw new InvalidOperationException($"Seat {seatId} is no longer available.");
                    seatPrices[seatId] = priceOverride ?? ticketPrice;
                }
                if (foundIds.Count != seatIds.Count)
                    throw new InvalidOperationException("One or more selected seats do not belong to this event.");
            }

            if (parkingSlotId.HasValue)
            {
                using var slotCmd = new SqlCommand(
                    "SELECT Status FROM ParkingSlots WITH (UPDLOCK, ROWLOCK) WHERE ParkingSlotId = @Id AND EventId = @EventId", conn, tx);
                slotCmd.Parameters.AddWithValue("@Id", parkingSlotId.Value);
                slotCmd.Parameters.AddWithValue("@EventId", eventId);
                using var r = await slotCmd.ExecuteReaderAsync();
                if (!await r.ReadAsync())
                    throw new InvalidOperationException("Parking slot not found for this event.");
                if (r.GetString(0) != "Available")
                    throw new InvalidOperationException("Selected parking slot is no longer available.");
            }

            var totalAmount = seatPrices.Values.Sum() + (parkingSlotId.HasValue ? parkingFee : 0);
            var holdExpiresAt = DateTime.UtcNow.AddMinutes(holdMinutes);

            int bookingId;
            using (var insertCmd = new SqlCommand(@"
                INSERT INTO Bookings (BookingNumber, CustomerId, EventId, Status, HoldExpiresAt, TotalAmount, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.BookingId
                VALUES ('PENDING', @CustomerId, @EventId, 'Pending', @HoldExpiresAt, @TotalAmount, SYSUTCDATETIME(), SYSUTCDATETIME())", conn, tx))
            {
                insertCmd.Parameters.AddWithValue("@CustomerId", customerId);
                insertCmd.Parameters.AddWithValue("@EventId", eventId);
                insertCmd.Parameters.AddWithValue("@HoldExpiresAt", holdExpiresAt);
                insertCmd.Parameters.AddWithValue("@TotalAmount", totalAmount);
                bookingId = (int)(await insertCmd.ExecuteScalarAsync())!;
            }

            var bookingNumber = $"BKG-{DateTime.UtcNow.Year}-{bookingId:D6}";
            using (var updCmd = new SqlCommand("UPDATE Bookings SET BookingNumber = @Num WHERE BookingId = @Id", conn, tx))
            {
                updCmd.Parameters.AddWithValue("@Num", bookingNumber);
                updCmd.Parameters.AddWithValue("@Id", bookingId);
                await updCmd.ExecuteNonQueryAsync();
            }

            foreach (var seatId in seatIds)
            {
                using var bsCmd = new SqlCommand(@"
                    INSERT INTO BookingSeats (BookingId, SeatId, PriceAtBooking) VALUES (@BookingId, @SeatId, @Price)", conn, tx);
                bsCmd.Parameters.AddWithValue("@BookingId", bookingId);
                bsCmd.Parameters.AddWithValue("@SeatId", seatId);
                bsCmd.Parameters.AddWithValue("@Price", seatPrices[seatId]);
                await bsCmd.ExecuteNonQueryAsync();

                using var updSeatCmd = new SqlCommand("UPDATE Seats SET Status = 'Held' WHERE SeatId = @Id", conn, tx);
                updSeatCmd.Parameters.AddWithValue("@Id", seatId);
                await updSeatCmd.ExecuteNonQueryAsync();
            }

            if (parkingSlotId.HasValue)
            {
                using var prCmd = new SqlCommand(@"
                    INSERT INTO ParkingReservations (BookingId, ParkingSlotId, FeeAtReservation) VALUES (@BookingId, @SlotId, @Fee)", conn, tx);
                prCmd.Parameters.AddWithValue("@BookingId", bookingId);
                prCmd.Parameters.AddWithValue("@SlotId", parkingSlotId.Value);
                prCmd.Parameters.AddWithValue("@Fee", parkingFee);
                await prCmd.ExecuteNonQueryAsync();

                using var updSlotCmd = new SqlCommand("UPDATE ParkingSlots SET Status = 'Held' WHERE ParkingSlotId = @Id", conn, tx);
                updSlotCmd.Parameters.AddWithValue("@Id", parkingSlotId.Value);
                await updSlotCmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return new BookingCreationResult { BookingId = bookingId, BookingNumber = bookingNumber, TotalAmount = totalAmount };
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static Booking Map(SqlDataReader r) => new Booking
    {
        BookingId = r.GetInt32(r.GetOrdinal("BookingId")),
        BookingNumber = r.GetString(r.GetOrdinal("BookingNumber")),
        CustomerId = r.GetInt32(r.GetOrdinal("CustomerId")),
        EventId = r.GetInt32(r.GetOrdinal("EventId")),
        Status = r.GetString(r.GetOrdinal("Status")),
        HoldExpiresAt = r["HoldExpiresAt"] as DateTime?,
        TotalAmount = r.GetDecimal(r.GetOrdinal("TotalAmount")),
        CreatedAt = r.GetDateTime(r.GetOrdinal("CreatedAt")),
        UpdatedAt = r.GetDateTime(r.GetOrdinal("UpdatedAt"))
    };

    public async Task<Booking?> GetByIdAsync(int bookingId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM Bookings WHERE BookingId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", bookingId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<List<Booking>> GetByCustomerIdAsync(int customerId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM Bookings WHERE CustomerId = @Id ORDER BY CreatedAt DESC", conn);
        cmd.Parameters.AddWithValue("@Id", customerId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<Booking>();
        while (await r.ReadAsync()) list.Add(Map(r));
        return list;
    }

    public async Task<List<Booking>> GetByEventIdAsync(int eventId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT * FROM Bookings WHERE EventId = @Id ORDER BY CreatedAt DESC", conn);
        cmd.Parameters.AddWithValue("@Id", eventId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<Booking>();
        while (await r.ReadAsync()) list.Add(Map(r));
        return list;
    }

    public async Task<List<string>> GetSeatCodesAsync(int bookingId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT s.SeatCode FROM BookingSeats bs JOIN Seats s ON s.SeatId = bs.SeatId
            WHERE bs.BookingId = @Id ORDER BY s.RowLabel, s.SeatNumber";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", bookingId);
        await conn.OpenAsync();
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<string>();
        while (await r.ReadAsync()) list.Add(r.GetString(0));
        return list;
    }

    public async Task<string?> GetParkingSlotNumberAsync(int bookingId)
    {
        using var conn = _db.CreateConnection();
        const string sql = @"
            SELECT p.SlotNumber FROM ParkingReservations pr JOIN ParkingSlots p ON p.ParkingSlotId = pr.ParkingSlotId
            WHERE pr.BookingId = @Id";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", bookingId);
        await conn.OpenAsync();
        var result = await cmd.ExecuteScalarAsync();
        return result as string;
    }

    public async Task<string?> GetEventNameAsync(int eventId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new SqlCommand("SELECT Name FROM Events WHERE EventId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", eventId);
        await conn.OpenAsync();
        var result = await cmd.ExecuteScalarAsync();
        return result as string;
    }

    public async Task CancelAsync(int bookingId)
    {
        using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();
        try
        {
            await ReleaseSeatsAndParkingAsync(conn, tx, bookingId);

            using var updCmd = new SqlCommand(
                "UPDATE Bookings SET Status = 'Cancelled', UpdatedAt = SYSUTCDATETIME() WHERE BookingId = @Id", conn, tx);
            updCmd.Parameters.AddWithValue("@Id", bookingId);
            await updCmd.ExecuteNonQueryAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// Scans for Pending bookings whose hold has expired and releases their seats/parking.
    /// Uses the same transactional release pattern as manual cancellation so it cannot
    /// double-release if it overlaps with a customer completing payment at the same moment
    /// (the UPDLOCK on the booking row serializes against ConfirmAfterPaymentAsync).
    /// </summary>
    public async Task<List<ExpiredBookingInfo>> ExpirePendingBookingsAsync()
    {
        using var conn = _db.CreateConnection();
        await conn.OpenAsync();

        var candidates = new List<ExpiredBookingInfo>();
        using (var selCmd = new SqlCommand(
            "SELECT BookingId, CustomerId, BookingNumber FROM Bookings WHERE Status = 'Pending' AND HoldExpiresAt < SYSUTCDATETIME()", conn))
        {
            using var r = await selCmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                candidates.Add(new ExpiredBookingInfo { BookingId = r.GetInt32(0), CustomerId = r.GetInt32(1), BookingNumber = r.GetString(2) });
        }

        var actuallyExpired = new List<ExpiredBookingInfo>();
        foreach (var candidate in candidates)
        {
            using var tx = conn.BeginTransaction();
            try
            {
                // Re-check status under lock in case payment completed between the SELECT above and now.
                using (var lockCmd = new SqlCommand(
                    "SELECT Status FROM Bookings WITH (UPDLOCK, ROWLOCK) WHERE BookingId = @Id", conn, tx))
                {
                    lockCmd.Parameters.AddWithValue("@Id", candidate.BookingId);
                    var status = (string)(await lockCmd.ExecuteScalarAsync())!;
                    if (status != "Pending")
                    {
                        await tx.CommitAsync();
                        continue;
                    }
                }

                await ReleaseSeatsAndParkingAsync(conn, tx, candidate.BookingId);

                using var updCmd = new SqlCommand(
                    "UPDATE Bookings SET Status = 'Expired', UpdatedAt = SYSUTCDATETIME() WHERE BookingId = @Id", conn, tx);
                updCmd.Parameters.AddWithValue("@Id", candidate.BookingId);
                await updCmd.ExecuteNonQueryAsync();

                await tx.CommitAsync();
                actuallyExpired.Add(candidate);
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        return actuallyExpired;
    }

    public async Task ConfirmAfterPaymentAsync(int bookingId)
    {
        using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();
        try
        {
            using var seatCmd = new SqlCommand(@"
                UPDATE s SET s.Status = 'Booked'
                FROM Seats s JOIN BookingSeats bs ON bs.SeatId = s.SeatId
                WHERE bs.BookingId = @Id", conn, tx);
            seatCmd.Parameters.AddWithValue("@Id", bookingId);
            await seatCmd.ExecuteNonQueryAsync();

            using var slotCmd = new SqlCommand(@"
                UPDATE p SET p.Status = 'Reserved'
                FROM ParkingSlots p JOIN ParkingReservations pr ON pr.ParkingSlotId = p.ParkingSlotId
                WHERE pr.BookingId = @Id", conn, tx);
            slotCmd.Parameters.AddWithValue("@Id", bookingId);
            await slotCmd.ExecuteNonQueryAsync();

            using var bookingCmd = new SqlCommand(
                "UPDATE Bookings SET Status = 'Confirmed', HoldExpiresAt = NULL, UpdatedAt = SYSUTCDATETIME() WHERE BookingId = @Id", conn, tx);
            bookingCmd.Parameters.AddWithValue("@Id", bookingId);
            await bookingCmd.ExecuteNonQueryAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static async Task ReleaseSeatsAndParkingAsync(SqlConnection conn, SqlTransaction tx, int bookingId)
    {
        using var seatCmd = new SqlCommand(@"
            UPDATE s SET s.Status = 'Available'
            FROM Seats s JOIN BookingSeats bs ON bs.SeatId = s.SeatId
            WHERE bs.BookingId = @Id", conn, tx);
        seatCmd.Parameters.AddWithValue("@Id", bookingId);
        await seatCmd.ExecuteNonQueryAsync();

        using var slotCmd = new SqlCommand(@"
            UPDATE p SET p.Status = 'Available'
            FROM ParkingSlots p JOIN ParkingReservations pr ON pr.ParkingSlotId = p.ParkingSlotId
            WHERE pr.BookingId = @Id", conn, tx);
        slotCmd.Parameters.AddWithValue("@Id", bookingId);
        await slotCmd.ExecuteNonQueryAsync();
    }
}
