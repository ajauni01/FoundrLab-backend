using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StartupBuilder.API.Models;

[Table("evangelists")]
public class Evangelist
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("validation_id")]
    public int ValidationId { get; set; }

    [Required]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("email")]
    public string? Email { get; set; }

    [Column("background_info")]
    public string? BackgroundInfo { get; set; }

    [Column("experience_level")]
    public string? ExperienceLevel { get; set; }

    [Column("pain_points")]
    public string? PainPoints { get; set; }

    [Column("interaction_status")]
    public string Status { get; set; } = "Not Started"; // Not Started, In Progress, Completed

    [Column("share_token")]
    public string ShareToken { get; set; } = Guid.NewGuid().ToString();

    [Column("total_sessions")]
    public int TotalSessions { get; set; } = 0;

    [Column("last_interaction")]
    public DateTime? LastInteraction { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("ValidationId")]
    public virtual Validation? Validation { get; set; }

    public virtual ICollection<EvangelistInteraction> Interactions { get; set; } = new List<EvangelistInteraction>();
}