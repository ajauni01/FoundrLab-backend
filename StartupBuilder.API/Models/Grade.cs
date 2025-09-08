using System.ComponentModel.DataAnnotations;

namespace StartupBuilder.API.Models
{
    public class Grade
    {
        public int Id { get; set; }
        
        [Required]
        public int StudentId { get; set; }
        
        [Required]
        public int EnrollmentId { get; set; }
        
        [Required]
        public string AssignmentName { get; set; } = string.Empty;
        
        [Range(0, 100)]
        public decimal Score { get; set; }
        
        public decimal MaxScore { get; set; } = 100;
        
        public string? Comments { get; set; }
        
        [Required]
        public int GradedByUserId { get; set; }
        
        public DateTime GradedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation properties
        public virtual ApplicationUser Student { get; set; } = null!;
        public virtual StudentEnrollment Enrollment { get; set; } = null!;
        public virtual ApplicationUser GradedBy { get; set; } = null!;
    }
}