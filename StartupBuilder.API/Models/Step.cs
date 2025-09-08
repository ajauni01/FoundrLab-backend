using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StartupBuilder.API.Models;

[Table("steps")]
public class Step
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("journey_id")]
    public int JourneyId { get; set; }

    [Required]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("location")]
    public string? Location { get; set; }

    [Column("information")]
    public string? Information { get; set; }

    [Required]
    [Column("order")]
    public int Order { get; set; }

    [Column("is_start_step")]
    public bool IsStartStep { get; set; } = false;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}