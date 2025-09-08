using System.ComponentModel.DataAnnotations;

namespace StartupBuilder.API.Models
{
    public class ApplicationUser
    {
        public int Id { get; set; }
        
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        
        [Required]
        public string FirstName { get; set; } = string.Empty;
        
        [Required]
        public string LastName { get; set; } = string.Empty;
        
        [Required]
        public UserRole Role { get; set; }
        
        public string? PasswordHash { get; set; }
        
        public bool PasswordSet { get; set; } = false;
        
        public string? PasswordResetToken { get; set; }
        
        public DateTime? PasswordResetTokenExpiry { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? LastLoginAt { get; set; }
        
        public bool IsActive { get; set; } = true;
        
        // Navigation properties
        public virtual ICollection<Course> CoursesCreated { get; set; } = new List<Course>();
        public virtual ICollection<Batch> BatchesCreated { get; set; } = new List<Batch>();
        public virtual ICollection<StudentEnrollment> Enrollments { get; set; } = new List<StudentEnrollment>();
        public virtual ICollection<Grade> Grades { get; set; } = new List<Grade>();
    }
    
    public enum UserRole
    {
        SuperAdmin = 1,
        Professor = 2,
        Student = 3
    }
}