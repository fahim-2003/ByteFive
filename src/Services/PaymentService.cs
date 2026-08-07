using EventParkingSystem.DTOs;
using EventParkingSystem.Repositories;

namespace EventParkingSystem.Services;

public interface IPaymentService
{
    Task<PaymentDueDto> GetAmountDueAsync(int bookingId, int requestingCustomerId, bool isAdmin);
    Task<PaymentResponseDto> PayAsync(int bookingId, int requestingCustomerId, bool isAdmin);
    Task<List<PaymentResponseDto>> GetByCustomerAsync(int customerId);
    Task<PaymentResponseDto> GetReceiptAsync(int paymentId, int requestingCustomerId, bool isAdmin);
}

public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _paymentRepo;
    private readonly IBookingRepository _bookingRepo;
    private readonly INotificationService _notifications;

    public PaymentService(IPaymentRepository paymentRepo, IBookingRepository bookingRepo, INotificationService notifications)
    {
        _paymentRepo = paymentRepo;
        _bookingRepo = bookingRepo;
        _notifications = notifications;
    }

    public async Task<PaymentDueDto> GetAmountDueAsync(int bookingId, int requestingCustomerId, bool isAdmin)
    {
        var booking = await _bookingRepo.GetByIdAsync(bookingId) ?? throw new ServiceException("Booking not found.", 404);
        if (!isAdmin && booking.CustomerId != requestingCustomerId)
            throw new ServiceException("You do not have access to this booking.", 403);

        var payment = await _paymentRepo.GetByBookingIdAsync(bookingId);
        return new PaymentDueDto { BookingId = bookingId, AmountDue = booking.TotalAmount, IsPaid = payment != null };
    }

    public async Task<PaymentResponseDto> PayAsync(int bookingId, int requestingCustomerId, bool isAdmin)
    {
        var booking = await _bookingRepo.GetByIdAsync(bookingId) ?? throw new ServiceException("Booking not found.", 404);
        if (!isAdmin && booking.CustomerId != requestingCustomerId)
            throw new ServiceException("You do not have access to this booking.", 403);

        // Rule: an already-expired booking cannot be paid for.
        if (booking.Status == "Expired" || booking.Status == "Cancelled")
            throw new ServiceException("This booking has expired or was cancelled and can no longer be paid for.", 400);

        if (booking.Status == "Confirmed")
            throw new ServiceException("This booking has already been paid for.", 400);

        // Rule: a payment cannot be recorded twice for the same booking (DB unique constraint backs this up too).
        var existing = await _paymentRepo.GetByBookingIdAsync(bookingId);
        if (existing != null)
            throw new ServiceException("A payment already exists for this booking.", 409);

        // Payment simulation — no real gateway. Marking as completed also confirms the booking
        // and flips seats/parking from Held to Booked/Reserved (BookingRepository.ConfirmAfterPaymentAsync).
        var paymentId = await _paymentRepo.CreateAsync(bookingId, booking.TotalAmount);
        await _bookingRepo.ConfirmAfterPaymentAsync(bookingId);
        await _notifications.CreateAsync(
            booking.CustomerId, "Payment Confirmed",
            $"Payment of ${booking.TotalAmount:0.00} received for booking {booking.BookingNumber}. Your booking is confirmed.",
            "Confirmation");

        var payment = await _paymentRepo.GetByIdAsync(paymentId);
        return ToDto(payment!, booking.BookingNumber);
    }

    public async Task<List<PaymentResponseDto>> GetByCustomerAsync(int customerId)
    {
        var payments = await _paymentRepo.GetByCustomerIdAsync(customerId);
        var result = new List<PaymentResponseDto>();
        foreach (var p in payments)
        {
            var booking = await _bookingRepo.GetByIdAsync(p.BookingId);
            result.Add(ToDto(p, booking?.BookingNumber ?? ""));
        }
        return result;
    }

    public async Task<PaymentResponseDto> GetReceiptAsync(int paymentId, int requestingCustomerId, bool isAdmin)
    {
        var payment = await _paymentRepo.GetByIdAsync(paymentId) ?? throw new ServiceException("Payment not found.", 404);
        var booking = await _bookingRepo.GetByIdAsync(payment.BookingId) ?? throw new ServiceException("Booking not found.", 404);

        if (!isAdmin && booking.CustomerId != requestingCustomerId)
            throw new ServiceException("You do not have access to this receipt.", 403);

        return ToDto(payment, booking.BookingNumber);
    }

    private static PaymentResponseDto ToDto(Models.Payment p, string bookingNumber) => new PaymentResponseDto
    {
        PaymentId = p.PaymentId,
        BookingId = p.BookingId,
        BookingNumber = bookingNumber,
        Amount = p.Amount,
        Status = p.Status,
        PaidAt = p.PaidAt
    };
}
