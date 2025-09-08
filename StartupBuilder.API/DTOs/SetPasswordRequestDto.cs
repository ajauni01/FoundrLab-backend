using System.ComponentModel.DataAnnotations;

namespace StartupBuilder.API.DTOs
{
    public class SetPasswordRequestDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        public string Password { get; set; } = string.Empty;
    }
}