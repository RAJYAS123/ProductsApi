using Microsoft.EntityFrameworkCore;
using ProductsApi.Data;
using ProductsApi.Models;

namespace ProductsApi.Services;

public class UserService
{
    private readonly AppDbContext _context;

    public UserService(AppDbContext context)
    {
        _context = context;
    }

    public static UserResponse ToResponse(User user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Email = user.Email,
        Role = user.Role,
        CreatedAtUtc = user.CreatedAtUtc
    };

    public async Task<(User? User, string? Error)> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var username = request.Username.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _context.Users.AnyAsync(u => u.Username == username, cancellationToken))
        {
            return (null, "Username is already taken.");
        }

        if (await _context.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return (null, "Email is already registered.");
        }

        var user = new User
        {
            Username = username,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = AppRoles.Viewer,
            CreatedAtUtc = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);

        return (user, null);
    }

    public async Task<User?> ValidateLoginAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var normalized = username.Trim();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == normalized, cancellationToken);

        if (user is null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            return null;
        }

        return user;
    }

    public async Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Users.FindAsync([id], cancellationToken);
    }

    public async Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .OrderBy(u => u.Username)
            .ToListAsync(cancellationToken);
    }

    public async Task EnsureSeedAdminAsync(IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        if (await _context.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var username = configuration["Auth:Username"];
        var password = configuration["Auth:Password"];

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var admin = new User
        {
            Username = username.Trim(),
            Email = $"{username.Trim().ToLowerInvariant()}@local.app",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = AppRoles.Admin,
            CreatedAtUtc = DateTime.UtcNow
        };

        _context.Users.Add(admin);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task EnsureAdminRoleFromConfigAsync(IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var username = configuration["Auth:Username"]?.Trim();
        if (string.IsNullOrWhiteSpace(username))
        {
            return;
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
        if (user is not null && user.Role != AppRoles.Admin)
        {
            user.Role = AppRoles.Admin;
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
