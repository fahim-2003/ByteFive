using EventParkingSystem.DTOs;
using EventParkingSystem.Repositories;

namespace EventParkingSystem.Services;

public interface IDashboardService
{
    Task<CustomerDashboardDto> GetCustomerDashboardAsync(int customerId);
    Task<AdminDashboardDto> GetAdminDashboardAsync();
}

public class DashboardService : IDashboardService
{
    private readonly IBookingService _bookingService;
    private readonly IPaymentService _paymentService;
    private readonly INotificationService _notificationService;
    private readonly IDashboardRepository _dashboardRepo;

    public DashboardService(
        IBookingService bookingService, IPaymentService paymentService,
        INotificationService notificationService, IDashboardRepository dashboardRepo)
    {
        _bookingService = bookingService;
        _paymentService = paymentService;
        _notificationService = notificationService;
        _dashboardRepo = dashboardRepo;
    }

    public async Task<CustomerDashboardDto> GetCustomerDashboardAsync(int customerId)
    {
        var bookings = await _bookingService.GetByCustomerAsync(customerId);
        var payments = await _paymentService.GetByCustomerAsync(customerId);
        var notifications = await _notificationService.GetByCustomerAsync(customerId);

        var upcoming = bookings
            .Where(b => b.Status is "Pending" or "Confirmed" && b.EventDate.Date >= DateTime.UtcNow.Date)
            .OrderBy(b => b.EventDate)
            .ToList();

        var withParking = bookings
            .Where(b => b.Status is "Pending" or "Confirmed" && !string.IsNullOrEmpty(b.ParkingSlotNumber))
            .OrderBy(b => b.EventDate)
            .ToList();

        return new CustomerDashboardDto
        {
            UpcomingBookings = upcoming,
            ReservedParking = withParking,
            RecentPayments = payments.OrderByDescending(p => p.PaidAt).Take(5).ToList(),
            UnreadNotificationCount = notifications.Count(n => !n.IsRead)
        };
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync()
    {
        var counts = await _dashboardRepo.GetAdminCountsAsync();
        return new AdminDashboardDto
        {
            TotalEvents = counts.TotalEvents,
            TotalBookings = counts.TotalBookings,
            AvailableSeats = counts.AvailableSeats,
            OccupiedParkingSlots = counts.OccupiedParkingSlots,
            TotalRevenue = counts.TotalRevenue,
            TotalCustomers = counts.TotalCustomers
        };
    }
}
