using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProductsApi.Configuration;
using ProductsApi.Data;
using ProductsApi.Models;

namespace ProductsApi.Services;

public class PasswordResetService
{
    private readonly AppDbContext _context;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(
        AppDbContext context,
        IOptions<JwtSettings> jwtOptions,
        ILogger<PasswordResetService> logger)
    {
        _context = context;
        _jwtSettings = jwtOptions.Value;
        _logger = logger;
    }

    public async Task<(string? PlainToken, DateTime? ExpiresAt)> CreateResetTokenAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == normalized, cancellationToken);
        if (user is null)
        {
            return (null, null);
        }

        var activeTokens = await _context.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.UsedAtUtc == null && t.ExpiresAtUtc > DateTime.UtcNow)
            .ToListAsync(cancellationToken);

        foreach (var t in activeTokens)
        {
            t.UsedAtUtc = DateTime.UtcNow;
        }

        var plain = TokenHashing.GenerateSecureToken();
        var expires = DateTime.UtcNow.AddHours(_jwtSettings.PasswordResetExpirationHours);
        _context.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = TokenHashing.Hash(plain),
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = expires
        });

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Password reset token created for user {UserId}", user.Id);

        return (plain, expires);
    }

    public async Task<string?> ResetPasswordAsync(string plainToken, string newPassword, CancellationToken cancellationToken = default)
    {
        var hash = TokenHashing.Hash(plainToken);
        var reset = await _context.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (reset is null || !reset.IsActive)
        {
            return "Invalid or expired reset token.";
        }

        reset.UsedAtUtc = DateTime.UtcNow;
        reset.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);

        var refreshTokens = await _context.RefreshTokens
            .Where(r => r.UserId == reset.UserId && r.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var refresh in refreshTokens)
        {
            refresh.RevokedAtUtc = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return null;
    }
}
