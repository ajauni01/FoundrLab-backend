using System.ComponentModel.DataAnnotations;

namespace StartupBuilder.API.Models
{
    public class StudentEnrollment
    {
        public int Id { get; set; }
        
        [Required]
        public int StudentId { get; set; }
        
        [Required]
        public int BatchId { get; set; }
        
        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
        
        public bool IsOnProbation { get; set; } = false;
        
        public string? ProbationReason { get; set; }
        
        public DateTime? ProbationDate { get; set; }
        
        public bool IsActive { get; set; } = true;
        
        // Navigation properties
        public virtual ApplicationUser Student { get; set; } = null!;
        public virtual Batch Batch { get; set; } = null!;
        public virtual ICollection<Grade> Grades { get; set; } = new List<Grade>();
    }
}