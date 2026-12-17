using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProductsApi.Models;
using ProductsApi.Services;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly JwtTokenService _jwtTokenService;
    private readonly UserService _userService;
    private readonly RefreshTokenService _refreshTokenService;
    private readonly PasswordResetService _passwordResetService;
    private readonly IWebHostEnvironment _environment;

    public AuthController(
        JwtTokenService jwtTokenService,
        UserService userService,
        RefreshTokenService refreshTokenService,
        PasswordResetService passwordResetService,
        IWebHostEnvironment environment)
    {
        _jwtTokenService = jwtTokenService;
        _userService = userService;
        _refreshTokenService = refreshTokenService;
        _passwordResetService = passwordResetService;
        _environment = environment;
    }

    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<UserResponse>> Register([FromBody] RegisterRequest request)
    {
        var (user, error) = await _userService.RegisterAsync(request);
        if (user is null)
        {
            return Conflict(new { message = error });
        }

        return CreatedAtAction(
            nameof(UsersController.GetUser),
            "Users",
            new { id = user.Id },
            UserService.ToResponse(user));
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var user = await _userService.ValidateLoginAsync(request.Username, request.Password);
        if (user is null)
        {
            return Unauthorized(new { message = "Invalid username or password." });
        }

        var (accessToken, accessExpires) = _jwtTokenService.CreateToken(user);
        var (refreshPlain, refreshExpires) = await _refreshTokenService.CreateAsync(user);

        return Ok(new LoginResponse
        {
            Token = accessToken,
            ExpiresAt = accessExpires,
            RefreshToken = refreshPlain,
            RefreshTokenExpiresAt = refreshExpires,
            Role = user.Role
        });
    }

    [HttpPost("refresh")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<LoginResponse>> Refresh([FromBody] RefreshTokenRequest request)
    {
        var (user, newRefresh, refreshExpires, error) = await _refreshTokenService.RotateAsync(request.RefreshToken);
        if (user is null || newRefresh is null || error is not null)
        {
            return Unauthorized(new { message = error });
        }

        var (accessToken, accessExpires) = _jwtTokenService.CreateToken(user);

        return Ok(new LoginResponse
        {
            Token = accessToken,
            ExpiresAt = accessExpires,
            RefreshToken = newRefresh,
            RefreshTokenExpiresAt = refreshExpires,
            Role = user.Role
        });
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ForgotPasswordResponse>> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        var (plain, expires) = await _passwordResetService.CreateResetTokenAsync(request.Email);

        var response = new ForgotPasswordResponse();
        if (_environment.IsDevelopment() && plain is not null)
        {
            response.ResetToken = plain;
            response.ExpiresAtUtc = expires;
        }

        return Ok(response);
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        var error = await _passwordResetService.ResetPasswordAsync(request.Token, request.NewPassword);
        if (error is not null)
        {
            return BadRequest(new { message = error });
        }

        return Ok(new { message = "Password has been reset. Please sign in again." });
    }
}
