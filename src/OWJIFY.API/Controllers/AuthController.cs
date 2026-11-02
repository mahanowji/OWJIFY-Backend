using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OWJIFY.Application.DTOs.Auth;
using OWJIFY.Application.Interfaces.Services;

namespace OWJIFY.API.Controllers;

[ApiExplorerSettings(GroupName = "auth")]
public class AuthController : BaseApiController
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        await _authService.RegisterAsync(request, cancellationToken);

        return OkResponse("Registration successful. Please check your email for verification instructions.");

    }


    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailRequest request,CancellationToken cancellationToken)
    {
        var response = await _authService.ConfirmEmailAsync(request,cancellationToken);

        return Ok(response);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await _authService.LoginAsync(request, cancellationToken);
        return OkResponse(response, "Login successful.");
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var response = await _authService.RefreshTokenAsync(request, cancellationToken);
        return OkResponse(response, "Token refreshed successfully.");
    }

    [Authorize]
    [HttpPost("revoke-token")]
    public async Task<IActionResult> RevokeToken([FromBody] string token, CancellationToken cancellationToken)
    {
        await _authService.RevokeTokenAsync(token, cancellationToken);
        return OkResponse("Token revoked successfully.");
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await _authService.ChangePasswordAsync(CurrentUserId, request, cancellationToken);
        return OkResponse("Password changed successfully.");
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await _authService.ForgotPasswordAsync(request, cancellationToken);
        return OkResponse("If the email exists, a password reset instruction has been sent.");
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await _authService.ResetPasswordAsync(request, cancellationToken);
        return OkResponse("Password reset successfully.");
    }

    [Authorize]
    [HttpPost("convert-to-professional")]
    public async Task<IActionResult> ConvertToProfessional([FromBody] ConvertToProfessionalRequest request, CancellationToken cancellationToken)
    {
        var response = await _authService.ConvertToProfessionalAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(response, "Account successfully converted to Professional.");
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        var profile = await _authService.GetCurrentUserProfileAsync(CurrentUserId, cancellationToken);
        return OkResponse(profile);
    }
}
