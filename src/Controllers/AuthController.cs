using EventParkingSystem.DTOs;
using EventParkingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventParkingSystem.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly IAuthService _service;
    public AuthController(IAuthService service) => _service = service;

    // POST /api/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var result = await _service.LoginAsync(dto);
        return Ok(result);
    }

    // GET /api/auth/verify-email?token=
    [HttpGet("verify-email")]
    public async Task<IActionResult> VerifyEmail([FromQuery] string token)
    {
        await _service.VerifyEmailAsync(token);
        return Ok(new ApiResponseDto { Success = true, Message = "Email verified successfully. You can now log in." });
    }

    // POST /api/auth/resend-verification
    [HttpPost("resend-verification")]
    public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationDto dto)
    {
        await _service.ResendVerificationAsync(dto);
        return Ok(new ApiResponseDto { Success = true, Message = "If the account exists and is unverified, a new verification email has been sent." });
    }

    // POST /api/auth/forgot-password
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        await _service.ForgotPasswordAsync(dto);
        return Ok(new ApiResponseDto { Success = true, Message = "If that email is registered, a password reset link has been sent." });
    }

    // POST /api/auth/reset-password
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        await _service.ResetPasswordAsync(dto);
        return Ok(new ApiResponseDto { Success = true, Message = "Password has been reset. You can now log in." });
    }
}
