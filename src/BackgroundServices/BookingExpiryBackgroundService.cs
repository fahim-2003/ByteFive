using EventParkingSystem.Repositories;
using EventParkingSystem.Services;

namespace EventParkingSystem.BackgroundServices;

public class BookingExpiryBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BookingExpiryBackgroundService> _logger;
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    public BookingExpiryBackgroundService(IServiceScopeFactory scopeFactory, ILogger<BookingExpiryBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var bookingRepo = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
                var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();

                var expired = await bookingRepo.ExpirePendingBookingsAsync();

                foreach (var booking in expired)
                {
                    await notifications.CreateAsync(
                        booking.CustomerId, "Booking Expired",
                        $"Booking {booking.BookingNumber} expired because payment wasn't completed in time. Seats and parking were released.",
                        "Cancellation");
                }

                if (expired.Count > 0)
                    _logger.LogInformation("Booking expiry sweep released {Count} expired booking(s).", expired.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Booking expiry sweep failed.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }
}