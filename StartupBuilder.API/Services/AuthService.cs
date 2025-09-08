using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BCrypt.Net;
using StartupBuilder.API.Data;
using StartupBuilder.API.Models;
using StartupBuilder.API.DTOs;

namespace StartupBuilder.API.Services;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public AuthService(ApplicationDbContext context, IConfiguration configuration, IWebHostEnvironment environment)
    {
        _context = context;
        _configuration = configuration;
        _environment = environment;
    }

    public async Task<ApplicationUser?> GetUserByIdAsync(int id)
    {
        return await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<ApplicationUser?> GetUserByEmailAsync(string email)
    {
        return await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<LoginResponseDto> LoginAsync(string email, string password)
    {
        var user = await GetUserByEmailAsync(email);
        if (user == null)
        {
            throw new ArgumentException("User not found with this email address.");
        }

        if (!user.PasswordSet || string.IsNullOrEmpty(user.PasswordHash))
        {
            throw new ArgumentException("Password not set for this account.");
        }

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Incorrect password provided.");
        }

        // Update last login
        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var token = GenerateJwtToken(user);
        return new LoginResponseDto
        {
            Token = token,
            User = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = user.Role.ToString(),
                PasswordSet = user.PasswordSet,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt
            }
        };
    }

    public async Task<LoginResponseDto> RegisterAsync(string email, string password, string? firstName = null, string? lastName = null)
    {
        var existingUser = await GetUserByEmailAsync(email);
        if (existingUser != null)
        {
            throw new InvalidOperationException("User with this email already exists");
        }

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);
        var user = new ApplicationUser
        {
            Email = email,
            FirstName = firstName ?? "",
            LastName = lastName ?? "",
            PasswordHash = hashedPassword,
            PasswordSet = true,
            Role = UserRole.Student, // Default role
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var token = GenerateJwtToken(user);
        return new LoginResponseDto
        {
            Token = token,
            User = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = user.Role.ToString(),
                PasswordSet = user.PasswordSet,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt
            }
        };
    }

    public async Task<LoginResponseDto> GetOrCreateDevUserAsync()
    {
        if (!IsDevelopmentMode())
        {
            throw new InvalidOperationException("Development mode not enabled");
        }

        // Check if SuperAdmin exists
        var superAdmin = await _context.Users.FirstOrDefaultAsync(u => u.Role == UserRole.SuperAdmin);
        
        if (superAdmin == null)
        {
            superAdmin = new ApplicationUser
            {
                Email = "aunik15711@gmail.com",
                FirstName = "Aunik",
                LastName = "Rahman",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("aunik01Pitoefl09@"),
                PasswordSet = true,
                Role = UserRole.SuperAdmin,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            _context.Users.Add(superAdmin);
            await _context.SaveChangesAsync();
        }
        else
        {
            superAdmin.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        var token = GenerateJwtToken(superAdmin);
        return new LoginResponseDto
        {
            Token = token,
            User = new UserDto
            {
                Id = superAdmin.Id,
                Email = superAdmin.Email,
                FirstName = superAdmin.FirstName,
                LastName = superAdmin.LastName,
                Role = superAdmin.Role.ToString(),
                PasswordSet = superAdmin.PasswordSet,
                CreatedAt = superAdmin.CreatedAt,
                LastLoginAt = superAdmin.LastLoginAt
            }
        };
    }

    public bool IsDevelopmentMode()
    {
        return _environment.IsDevelopment() || 
               Environment.GetEnvironmentVariable("NODE_ENV") == "development";
    }

    public string GenerateJwtToken(ApplicationUser user)
    {
        var jwtKey = Environment.GetEnvironmentVariable("JWT_SECRET") ?? 
                     _configuration["Jwt:Key"] ?? 
                     "your-super-secret-jwt-key-that-should-be-in-environment";
        
        var key = Encoding.ASCII.GetBytes(jwtKey);
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("user_id", user.Id.ToString()),
                new Claim("email", user.Email ?? ""),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            }),
            Expires = DateTime.UtcNow.AddDays(7),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    public async Task<bool> LogoutAsync(int userId)
    {
        // Update last logout or implement session invalidation if needed
        return true;
    }

    public async Task<CurrentUserDto?> GetCurrentUserAsync(int userId)
    {
        var user = await GetUserByIdAsync(userId);
        if (user == null) return null;

        return new CurrentUserDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Role = user.Role.ToString(),
            PasswordSet = user.PasswordSet,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt
        };
    }

    public async Task<bool> ValidatePasswordResetTokenAsync(string email, string token)
    {
        var user = await GetUserByEmailAsync(email);
        return user?.PasswordResetToken == token && 
               user?.PasswordResetTokenExpiry > DateTime.UtcNow;
    }

    public async Task<ApplicationUser> CreateUserAsync(string firstName, string lastName, string email, UserRole role)
    {
        var user = new ApplicationUser
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Role = role,
            IsActive = true,
            PasswordSet = false, // They'll set password via reset flow
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task<string> GeneratePasswordResetTokenAsync(string email)
    {
        var user = await GetUserByEmailAsync(email);
        if (user == null)
        {
            throw new ArgumentException("User not found");
        }

        // Generate a secure random token
        var token = Guid.NewGuid().ToString("N")[..16]; // 16 character token
        user.PasswordResetToken = token;
        user.PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(24); // Valid for 24 hours

        await _context.SaveChangesAsync();
        return token;
    }

    public async Task<bool> SetUserPasswordAsync(string email, string password)
    {
        var user = await GetUserByEmailAsync(email);
        if (user == null)
        {
            return false;
        }

        // Hash the password and set it
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
        user.PasswordSet = true;
        user.PasswordResetToken = null; // Clear any reset tokens
        user.PasswordResetTokenExpiry = null;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<ApplicationUser>> GetAllUsersAsync()
    {
        return await _context.Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.Role)
            .ThenBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .ToListAsync();
    }

    public async Task<bool> DeleteUserAsync(int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            return false;
        }

        // Soft delete by setting IsActive to false
        user.IsActive = false;
        await _context.SaveChangesAsync();
        return true;
    }
}