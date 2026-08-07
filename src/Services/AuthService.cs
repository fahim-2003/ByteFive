using EventParkingSystem.DTOs;
using EventParkingSystem.Helpers;
using EventParkingSystem.Repositories;
using Microsoft.Extensions.Options;

namespace EventParkingSystem.Services;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginDto dto);
    Task VerifyEmailAsync(string rawToken);
    Task ResendVerificationAsync(ResendVerificationDto dto);
    Task ForgotPasswordAsync(ForgotPasswordDto dto);
    Task ResetPasswordAsync(ResetPasswordDto dto);
}

public class AuthService : IAuthService
{
    private readonly ICustomerRepository _repo;
    private readonly IEmailService _email;
    private readonly JwtSettings _jwt;

    public AuthService(ICustomerRepository repo, IEmailService email, IOptions<JwtSettings> jwt)
    {
        _repo = repo;
        _email = email;
        _jwt = jwt.Value;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginDto dto)
    {
        var customer = await _repo.GetByEmailAsync(dto.Email.Trim().ToLowerInvariant())
            ?? throw new ServiceException("Invalid email or password.", 401);

        if (!PasswordHelper.Verify(dto.Password, customer.PasswordHash))
            throw new ServiceException("Invalid email or password.", 401);

        // Rule: deactivated accounts cannot log in.
        if (customer.Status == "Deactivated")
            throw new ServiceException("This account has been deactivated. Contact support.", 403);

        // Rule: unverified accounts cannot log in.
        if (!customer.EmailVerified)
            throw new ServiceException("Please verify your email address before logging in.", 403);

        var (token, expiresAt) = JwtHelper.GenerateToken(
            customer.CustomerId, customer.Email, customer.Role, customer.FullName, _jwt);

        return new LoginResponseDto
        {
            Token = token,
            CustomerId = customer.CustomerId,
            FullName = customer.FullName,
            Role = customer.Role,
            ExpiresAt = expiresAt
        };
    }

    public async Task VerifyEmailAsync(string rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            throw new ServiceException("Verification token is required.");

        var hashed = SecureTokenHelper.HashToken(rawToken);
        var customer = await _repo.GetByEmailVerificationTokenAsync(hashed)
            ?? throw new ServiceException("Invalid or expired verification token.", 400);

        if (customer.EmailVerificationTokenExpiresAt == null || customer.EmailVerificationTokenExpiresAt < DateTime.UtcNow)
            throw new ServiceException("Verification token has expired. Please request a new one.", 400);

        await _repo.MarkEmailVerifiedAsync(customer.CustomerId);
    }

    public async Task ResendVerificationAsync(ResendVerificationDto dto)
    {
        var customer = await _repo.GetByEmailAsync(dto.Email.Trim().ToLowerInvariant());
        if (customer == null || customer.EmailVerified)
            return; // Don't leak account existence / already-verified state.

        var rawToken = SecureTokenHelper.GenerateRawToken();
        var hashedToken = SecureTokenHelper.HashToken(rawToken);

        // Resending invalidates the previous token by overwriting it.
        await _repo.SetEmailVerificationTokenAsync(customer.CustomerId, hashedToken, DateTime.UtcNow.AddHours(24));
        await _email.SendEmailVerificationAsync(customer.Email, customer.FullName, rawToken);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var customer = await _repo.GetByEmailAsync(dto.Email.Trim().ToLowerInvariant());
        if (customer == null)
            return; // Generic success response regardless — never reveal which emails exist.

        var rawToken = SecureTokenHelper.GenerateRawToken();
        var hashedToken = SecureTokenHelper.HashToken(rawToken);

        await _repo.SetPasswordResetTokenAsync(customer.CustomerId, hashedToken, DateTime.UtcNow.AddMinutes(45));
        await _email.SendPasswordResetAsync(customer.Email, customer.FullName, rawToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Token) || string.IsNullOrWhiteSpace(dto.NewPassword))
            throw new ServiceException("Token and new password are required.");

        var hashed = SecureTokenHelper.HashToken(dto.Token);
        var customer = await _repo.GetByPasswordResetTokenAsync(hashed)
            ?? throw new ServiceException("Invalid or expired reset token.", 400);

        if (customer.PasswordResetTokenExpiresAt == null || customer.PasswordResetTokenExpiresAt < DateTime.UtcNow)
            throw new ServiceException("Reset token has expired. Please request a new one.", 400);

        var newHash = PasswordHelper.Hash(dto.NewPassword);
        await _repo.ResetPasswordAsync(customer.CustomerId, newHash);
    }
}
