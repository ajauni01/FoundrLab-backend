using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StartupBuilder.API.Models;

[Table("evangelist_reports")]
public class EvangelistReport
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("validation_id")]
    public int ValidationId { get; set; }

    [Column("synthesis_summary")]
    public string? SynthesisSummary { get; set; }

    [Column("christensen_analysis")]
    public string? ChristensenAnalysis { get; set; } // JSON with framework categories

    [Column("core_pain_points")]
    public string? CorePainPoints { get; set; } // JSON array

    [Column("risks_and_flags")]
    public string? RisksAndFlags { get; set; } // JSON array

    [Column("opportunities")]
    public string? Opportunities { get; set; } // JSON array

    [Column("pivot_suggestions")]
    public string? PivotSuggestions { get; set; } // JSON array

    [Column("recommendation")]
    public string Recommendation { get; set; } = "Pending"; // Go, No-Go, Pivot

    [Column("confidence_score")]
    public decimal? ConfidenceScore { get; set; }

    [Column("total_evangelists")]
    public int TotalEvangelists { get; set; }

    [Column("completed_interactions")]
    public int CompletedInteractions { get; set; }

    [Column("average_sentiment")]
    public decimal? AverageSentiment { get; set; }

    [Column("generated_at")]
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("ValidationId")]
    public virtual Validation? Validation { get; set; }
}