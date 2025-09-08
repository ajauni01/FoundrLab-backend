using System.ComponentModel.DataAnnotations;

namespace StartupBuilder.API.Models
{
    public class Announcement
    {
        public int Id { get; set; }
        
        [Required]
        public string Title { get; set; } = string.Empty;
        
        [Required]
        public string Content { get; set; } = string.Empty;
        
        [Required]
        public int CreatedByUserId { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public bool IsGlobal { get; set; } = false;
        
        public int? BatchId { get; set; }
        
        public bool IsActive { get; set; } = true;
        
        public AnnouncementPriority Priority { get; set; } = AnnouncementPriority.Normal;
        
        // Navigation properties
        public virtual ApplicationUser CreatedBy { get; set; } = null!;
        public virtual Batch? Batch { get; set; }
    }
    
    public enum AnnouncementPriority
    {
        Low = 1,
        Normal = 2,
        High = 3,
        Urgent = 4
    }
}