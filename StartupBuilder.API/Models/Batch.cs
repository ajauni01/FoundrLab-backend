using System.ComponentModel.DataAnnotations;

namespace StartupBuilder.API.Models
{
    public class Batch
    {
        public int Id { get; set; }
        
        [Required]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        public int CourseId { get; set; }
        
        [Required]
        public int ProfessorId { get; set; }
        
        public DateTime StartDate { get; set; }
        
        public DateTime? EndDate { get; set; }
        
        public int MaxStudents { get; set; } = 50;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public bool IsActive { get; set; } = true;
        
        // Navigation properties
        public virtual Course Course { get; set; } = null!;
        public virtual ApplicationUser Professor { get; set; } = null!;
        public virtual ICollection<StudentEnrollment> Enrollments { get; set; } = new List<StudentEnrollment>();
    }
}