using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using StartupBuilder.API.DTOs;
using StartupBuilder.API.Services;
using StartupBuilder.API.Models;
using System.Security.Claims;

namespace StartupBuilder.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthenticationController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthenticationController> _logger;

        public AuthenticationController(
            IAuthService authService,
            ILogger<AuthenticationController> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        [HttpPost("signin")]
        public async Task<ActionResult<LoginResponseDto>> SignIn([FromBody] LoginRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Invalid request data." });

            try
            {
                var result = await _authService.LoginAsync(request.Email, request.Password);
                
                // Create authentication cookie
                var user = await _authService.GetUserByEmailAsync(request.Email);
                if (user != null)
                {
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                        new Claim(ClaimTypes.Email, user.Email),
                        new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                        new Claim(ClaimTypes.Role, user.Role.ToString())
                    };

                    var identity = new ClaimsIdentity(claims, "Cookies");
                    var principal = new ClaimsPrincipal(identity);

                    await HttpContext.SignInAsync("Cookies", principal);
                }

                return Ok(new { success = true, message = "Login successful.", user = result.User });
            }
            catch (ArgumentException ex) when (ex.Message.Contains("User not found"))
            {
                return BadRequest(new { success = false, message = "No account found with this email address.", errorType = "email_not_found" });
            }
            catch (ArgumentException ex) when (ex.Message.Contains("Password not set"))
            {
                return BadRequest(new { success = false, message = "Account found but password not set. Please use 'Forgot Password' to set your password.", errorType = "password_not_set" });
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized(new { success = false, message = "Incorrect password. Please check your password and try again.", errorType = "wrong_password" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login failed for email: {Email}", request.Email);
                return StatusCode(500, new { success = false, message = "Server connection error. Please try again in a moment.", errorType = "server_error" });
            }
        }

        [HttpPost("logout")]
        [Authorize]
        public async Task<ActionResult> Logout()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
            {
                await _authService.LogoutAsync(userId);
            }

            await HttpContext.SignOutAsync("Cookies");
            
            return Ok(new { success = true, message = "Logged out successfully." });
        }

        [HttpPost("dev-signin")]
        public async Task<ActionResult> DevSignIn()
        {
            try
            {
                // Development mode quick login for SuperAdmin when DB issues occur
                if (!_authService.IsDevelopmentMode())
                {
                    return BadRequest(new { success = false, message = "Development mode not enabled." });
                }

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, "1"),
                    new Claim(ClaimTypes.Email, "aunik15711@gmail.com"),
                    new Claim(ClaimTypes.Name, "Aunik Rahman"),
                    new Claim(ClaimTypes.Role, "SuperAdmin")
                };

                var identity = new ClaimsIdentity(claims, "Cookies");
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync("Cookies", principal);

                return Ok(new { 
                    success = true, 
                    message = "Development login successful.",
                    user = new {
                        id = 1,
                        email = "aunik15711@gmail.com",
                        firstName = "Aunik",
                        lastName = "Rahman",
                        role = "SuperAdmin",
                        passwordSet = true
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Development login failed");
                return StatusCode(500, new { success = false, message = "Development login failed." });
            }
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<CurrentUserDto>> GetCurrentUser()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "Invalid user session." });
            }

            var user = await _authService.GetCurrentUserAsync(userId);
            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            return Ok(user);
        }

        [HttpGet("validate-reset-token")]
        public async Task<ActionResult> ValidateResetToken([FromQuery] string email, [FromQuery] string token)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
            {
                return BadRequest(new { success = false, message = "Email and token are required." });
            }

            var isValid = await _authService.ValidatePasswordResetTokenAsync(email, token);
            return Ok(new { success = isValid });
        }

        [HttpGet("check-auth")]
        public ActionResult CheckAuth()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var emailClaim = User.FindFirst(ClaimTypes.Email)?.Value;
                var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value;

                return Ok(new
                {
                    authenticated = true,
                    userId = userIdClaim,
                    email = emailClaim,
                    role = roleClaim
                });
            }

            return Ok(new { authenticated = false });
        }

        [HttpPost("check-user-exists")]
        public async Task<ActionResult> CheckUserExists([FromBody] CheckUserRequestDto request)
        {
            try {
                var user = await _authService.GetUserByEmailAsync(request.Email);
                return Ok(new { 
                    exists = user != null,
                    passwordSet = user?.PasswordSet ?? false,
                    firstName = user?.FirstName,
                    lastName = user?.LastName,
                    role = user?.Role.ToString()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to check user existence");
                return StatusCode(500, new { success = false, message = "Failed to check user." });
            }
        }

        [HttpPost("set-password")]
        public async Task<ActionResult> SetPassword([FromBody] SetPasswordRequestDto request)
        {
            try {
                var user = await _authService.GetUserByEmailAsync(request.Email);
                if (user == null)
                {
                    return BadRequest(new { success = false, message = "User not found." });
                }

                if (user.PasswordSet)
                {
                    return BadRequest(new { success = false, message = "Password already set for this account." });
                }

                // Set the password
                await _authService.SetUserPasswordAsync(request.Email, request.Password);

                // Create authentication cookie
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                    new Claim(ClaimTypes.Role, user.Role.ToString())
                };

                var identity = new ClaimsIdentity(claims, "Cookies");
                var principal = new ClaimsPrincipal(identity);
                await HttpContext.SignInAsync("Cookies", principal);

                return Ok(new { 
                    success = true, 
                    message = "Password set successfully.",
                    user = new {
                        id = user.Id,
                        email = user.Email,
                        firstName = user.FirstName,
                        lastName = user.LastName,
                        role = user.Role.ToString()
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set password");
                return StatusCode(500, new { success = false, message = "Failed to set password." });
            }
        }

        [HttpGet("users")]
        [Authorize(Roles = "0,SuperAdmin")] // Only SuperAdmin can view all users
        public async Task<ActionResult> GetAllUsers()
        {
            try
            {
                var users = await _authService.GetAllUsersAsync();
                var userDtos = users.Select(u => new UserDto
                {
                    Id = u.Id,
                    Email = u.Email,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Role = u.Role.ToString(),
                    PasswordSet = u.PasswordSet,
                    CreatedAt = u.CreatedAt,
                    LastLoginAt = u.LastLoginAt,
                    IsActive = u.IsActive
                }).ToList();

                return Ok(userDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve users");
                return StatusCode(500, new { success = false, message = "Failed to retrieve users." });
            }
        }

        [HttpDelete("users/{id}")]
        [Authorize(Roles = "0,SuperAdmin")] // Only SuperAdmin can delete users
        public async Task<ActionResult> DeleteUser(int id)
        {
            try
            {
                // Prevent SuperAdmin from deleting themselves
                var currentUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(currentUserIdClaim, out int currentUserId) && currentUserId == id)
                {
                    return BadRequest(new { success = false, message = "Cannot delete your own account." });
                }

                var success = await _authService.DeleteUserAsync(id);
                if (success)
                {
                    return Ok(new { success = true, message = "User deleted successfully." });
                }
                else
                {
                    return NotFound(new { success = false, message = "User not found." });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete user with ID {UserId}", id);
                return StatusCode(500, new { success = false, message = "Failed to delete user." });
            }
        }

        [HttpPost("create-student")]
        [Authorize(Roles = "1")] // Only Professor (role 1) can create students
        public async Task<ActionResult> CreateStudent([FromBody] CreateUserRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Invalid request data." });

            try
            {
                // Check if user already exists
                var existingUser = await _authService.GetUserByEmailAsync(request.Email);
                if (existingUser != null)
                {
                    return BadRequest(new { success = false, message = "A user with this email already exists." });
                }

                // Force role to Student for this endpoint
                var role = UserRole.Student;

                // Create user without password (they'll set it via password reset)
                var newUser = await _authService.CreateUserAsync(
                    request.FirstName, 
                    request.LastName, 
                    request.Email, 
                    role);

                // Generate password reset token for the new user
                var resetToken = await _authService.GeneratePasswordResetTokenAsync(request.Email);

                return Ok(new { 
                    success = true, 
                    message = "Student created successfully. Password reset token generated.",
                    user = new {
                        id = newUser.Id,
                        email = newUser.Email,
                        firstName = newUser.FirstName,
                        lastName = newUser.LastName,
                        role = newUser.Role.ToString()
                    },
                    resetToken = resetToken // In a real app, this would be sent via email
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create student");
                return StatusCode(500, new { success = false, message = "Failed to create student." });
            }
        }

        [HttpPost("create-user")]
        [Authorize(Roles = "0,SuperAdmin,1,Professor")] // SuperAdmin and Professor can create users
        public async Task<ActionResult> CreateUser([FromBody] CreateUserRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Invalid request data." });

            try
            {
                // Check if user already exists
                var existingUser = await _authService.GetUserByEmailAsync(request.Email);
                if (existingUser != null)
                {
                    return BadRequest(new { success = false, message = "A user with this email already exists." });
                }

                // Parse role
                UserRole role;
                if (!Enum.TryParse<UserRole>(request.Role, out role))
                {
                    return BadRequest(new { success = false, message = "Invalid role specified." });
                }

                // Check if the requesting user has permission to create this role
                var currentUserRole = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;
                if (currentUserRole == "1" || currentUserRole == "Professor")
                {
                    // Professors can only create Students
                    if (role != UserRole.Student)
                    {
                        return Forbid("Professors can only create Student accounts.");
                    }
                }

                // Create user without password (they'll set it via password reset)
                var newUser = await _authService.CreateUserAsync(
                    request.FirstName, 
                    request.LastName, 
                    request.Email, 
                    role);

                // Generate password reset token for the new user
                var resetToken = await _authService.GeneratePasswordResetTokenAsync(request.Email);

                return Ok(new { 
                    success = true, 
                    message = $"{request.Role} created successfully. Password reset token generated.",
                    user = new {
                        id = newUser.Id,
                        email = newUser.Email,
                        firstName = newUser.FirstName,
                        lastName = newUser.LastName,
                        role = newUser.Role.ToString()
                    },
                    resetToken = resetToken // In a real app, this would be sent via email
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create user");
                return StatusCode(500, new { success = false, message = "Failed to create user." });
            }
        }

        [HttpGet("students")]
        [Authorize(Roles = "SuperAdmin,Professor")]
        public async Task<IActionResult> GetStudents()
        {
            try
            {
                var currentUserRole = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;
                
                // Get all users with Student role
                var allUsers = await _authService.GetAllUsersAsync();
                var students = allUsers
                    .Where(u => u.Role == UserRole.Student && u.IsActive)
                    .Select(u => new {
                        id = u.Id,
                        firstName = u.FirstName,
                        lastName = u.LastName,
                        email = u.Email,
                        passwordSet = u.PasswordSet,
                        createdAt = u.CreatedAt,
                        lastLoginAt = u.LastLoginAt,
                        isActive = u.IsActive
                    })
                    .ToList();

                return Ok(new { 
                    success = true, 
                    students = students,
                    count = students.Count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to fetch students");
                return StatusCode(500, new { success = false, message = "Failed to fetch students." });
            }
        }
    }
}