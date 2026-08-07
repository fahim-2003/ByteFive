using EventParkingSystem.DTOs;
using EventParkingSystem.Helpers;
using EventParkingSystem.Models;
using EventParkingSystem.Repositories;

namespace EventParkingSystem.Services;

public class ServiceException : Exception
{
    public int StatusCode { get; }
    public ServiceException(string message, int statusCode = 400) : base(message) => StatusCode = statusCode;
}

public interface ICustomerService
{
    Task<int> RegisterAsync(RegisterCustomerDto dto);
    Task<CustomerProfileDto> GetProfileAsync(int customerId);
    Task UpdateProfileAsync(int customerId, UpdateCustomerDto dto);
    Task<List<CustomerListItemDto>> SearchAsync(string? search);
    Task DeactivateAsync(int customerId);
    Task ReactivateAsync(int customerId);
}

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _repo;
    private readonly IEmailService _email;

    public CustomerService(ICustomerRepository repo, IEmailService email)
    {
        _repo = repo;
        _email = email;
    }

    public async Task<int> RegisterAsync(RegisterCustomerDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            throw new ServiceException("FullName, Email and Password are required.");

        var existing = await _repo.GetByEmailAsync(dto.Email.Trim().ToLowerInvariant());
        if (existing != null)
            throw new ServiceException("Email is already registered.", 409);

        var rawToken = SecureTokenHelper.GenerateRawToken();
        var hashedToken = SecureTokenHelper.HashToken(rawToken);

        var customer = new Customer
        {
            FullName = dto.FullName.Trim(),
            Email = dto.Email.Trim().ToLowerInvariant(),
            PhoneNumber = dto.PhoneNumber,
            PasswordHash = PasswordHelper.Hash(dto.Password),
            Status = "Active",
            EmailVerified = false,
            EmailVerificationToken = hashedToken,
            EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddHours(24),
            Role = "Customer"
        };

        var id = await _repo.CreateAsync(customer);
        await _email.SendEmailVerificationAsync(customer.Email, customer.FullName, rawToken);
        return id;
    }

    public async Task<CustomerProfileDto> GetProfileAsync(int customerId)
    {
        var c = await _repo.GetByIdAsync(customerId) ?? throw new ServiceException("Customer not found.", 404);
        var (total, upcoming) = await _repo.GetBookingCountsAsync(customerId);
        return new CustomerProfileDto
        {
            CustomerId = c.CustomerId,
            FullName = c.FullName,
            Email = c.Email,
            PhoneNumber = c.PhoneNumber,
            Status = c.Status,
            EmailVerified = c.EmailVerified,
            Role = c.Role,
            CreatedAt = c.CreatedAt,
            TotalBookings = total,
            UpcomingBookings = upcoming
        };
    }

    public async Task UpdateProfileAsync(int customerId, UpdateCustomerDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName))
            throw new ServiceException("FullName is required.");
        _ = await _repo.GetByIdAsync(customerId) ?? throw new ServiceException("Customer not found.", 404);
        await _repo.UpdateProfileAsync(customerId, dto.FullName.Trim(), dto.PhoneNumber);
    }

    public async Task<List<CustomerListItemDto>> SearchAsync(string? search)
    {
        var customers = await _repo.SearchAsync(string.IsNullOrWhiteSpace(search) ? null : search.Trim());
        return customers.Select(c => new CustomerListItemDto
        {
            CustomerId = c.CustomerId,
            FullName = c.FullName,
            Email = c.Email,
            Status = c.Status,
            EmailVerified = c.EmailVerified,
            CreatedAt = c.CreatedAt
        }).ToList();
    }

    public async Task DeactivateAsync(int customerId)
    {
        _ = await _repo.GetByIdAsync(customerId) ?? throw new ServiceException("Customer not found.", 404);
        var activeFutureBookings = await _repo.CountActiveFutureBookingsAsync(customerId);
        if (activeFutureBookings > 0)
            throw new ServiceException(
                "Customer has active future bookings. Cancel or transfer them before deactivating.", 400);

        await _repo.SetStatusAsync(customerId, "Deactivated");
    }

    public async Task ReactivateAsync(int customerId)
    {
        _ = await _repo.GetByIdAsync(customerId) ?? throw new ServiceException("Customer not found.", 404);
        await _repo.SetStatusAsync(customerId, "Active");
    }
}
