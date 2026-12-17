using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProductsApi.Configuration;
using ProductsApi.Data;
using ProductsApi.Models;

namespace ProductsApi.Services;

public class RefreshTokenService
{
    private readonly AppDbContext _context;
    private readonly JwtSettings _jwtSettings;

    public RefreshTokenService(AppDbContext context, IOptions<JwtSettings> jwtOptions)
    {
        _context = context;
        _jwtSettings = jwtOptions.Value;
    }

    public async Task<(string PlainToken, DateTime ExpiresAtUtc)> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        var plain = TokenHashing.GenerateSecureToken();
        var expiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        var entity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = TokenHashing.Hash(plain),
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = expiresAt
        };

        _context.RefreshTokens.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return (plain, expiresAt);
    }

    public async Task<(User? User, string? NewRefreshPlain, DateTime RefreshExpires, string? Error)> RotateAsync(
        string plainRefreshToken,
        CancellationToken cancellationToken = default)
    {
        var hash = TokenHashing.Hash(plainRefreshToken);
        var stored = await _context.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (stored is null || !stored.IsActive)
        {
            return (null, null, default, "Invalid or expired refresh token.");
        }

        stored.RevokedAtUtc = DateTime.UtcNow;

        var plain = TokenHashing.GenerateSecureToken();
        var expiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        var newEntity = new RefreshToken
        {
            UserId = stored.UserId,
            TokenHash = TokenHashing.Hash(plain),
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = expiresAt
        };

        stored.ReplacedByTokenHash = newEntity.TokenHash;
        _context.RefreshTokens.Add(newEntity);
        await _context.SaveChangesAsync(cancellationToken);

        return (stored.User, plain, expiresAt, null);
    }
}
