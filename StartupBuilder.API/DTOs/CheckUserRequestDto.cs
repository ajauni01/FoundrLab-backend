using System.ComponentModel.DataAnnotations;

namespace StartupBuilder.API.DTOs
{
    public class CheckUserRequestDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}