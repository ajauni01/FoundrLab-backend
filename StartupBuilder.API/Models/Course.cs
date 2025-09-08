using System.ComponentModel.DataAnnotations;

namespace StartupBuilder.API.Models
{
    public class Course
    {
        public int Id { get; set; }
        
        [Required]
        public string Name { get; set; } = string.Empty;
        
        public string Description { get; set; } = string.Empty;
        
        [Required]
        public int CreatedByUserId { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public bool IsActive { get; set; } = true;
        
        // Navigation properties
        public virtual ApplicationUser CreatedBy { get; set; } = null!;
        public virtual ICollection<Batch> Batches { get; set; } = new List<Batch>();
    }
}