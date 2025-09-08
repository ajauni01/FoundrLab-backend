using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StartupBuilder.API.Models;

[Table("problems")]
public class Problem
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("user_id")]
    public int UserId { get; set; }

    [Required]
    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [Required]
    [Column("description")]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Column("domain")]
    public string Domain { get; set; } = string.Empty;

    [Column("tags")]
    public string[]? Tags { get; set; }

    [Column("is_ai_generated")]
    public bool IsAiGenerated { get; set; } = false;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [Column("difficulty")]
    public string? Difficulty { get; set; } = string.Empty;

    [Column("market_size")]
    public string? MarketSize { get; set; } = string.Empty;

    [Column("interest_level")]
    public string? InterestLevel { get; set; }

    [Column("reason")]
    public string? Reason { get; set; }

    [Column("parent_problem_id")]
    public int? ParentProblemId { get; set; }
}