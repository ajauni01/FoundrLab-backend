using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StartupBuilder.API.Models;

[Table("actions")]
public class Action
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("step_id")]
    public int StepId { get; set; }

    [Required]
    [Column("text")]
    public string Text { get; set; } = string.Empty;

    [Column("description")]
    public string? Description { get; set; }

    [Column("target_step_id")]
    public int? TargetStepId { get; set; }

    [Column("is_end_of_journey")]
    public bool IsEndOfJourney { get; set; } = false;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}