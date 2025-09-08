using StartupBuilder.API.Models;
using StartupBuilder.API.DTOs;

namespace StartupBuilder.API.Services;

public interface IAuthService
{
    Task<ApplicationUser?> GetUserByIdAsync(int id);
    Task<ApplicationUser?> GetUserByEmailAsync(string email);
    Task<LoginResponseDto> LoginAsync(string email, string password);
    Task<LoginResponseDto> RegisterAsync(string email, string password, string? firstName = null, string? lastName = null);
    Task<LoginResponseDto> GetOrCreateDevUserAsync();
    Task<bool> LogoutAsync(int userId);
    Task<CurrentUserDto?> GetCurrentUserAsync(int userId);
    Task<bool> ValidatePasswordResetTokenAsync(string email, string token);
    Task<ApplicationUser> CreateUserAsync(string firstName, string lastName, string email, UserRole role);
    Task<string> GeneratePasswordResetTokenAsync(string email);
    Task<bool> SetUserPasswordAsync(string email, string password);
    Task<List<ApplicationUser>> GetAllUsersAsync();
    Task<bool> DeleteUserAsync(int userId);
    bool IsDevelopmentMode();
    string GenerateJwtToken(ApplicationUser user);
}