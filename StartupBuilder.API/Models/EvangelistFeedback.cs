using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StartupBuilder.API.Models;

[Table("evangelist_feedback")]
public class EvangelistFeedback
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("validation_id")]
    public int ValidationId { get; set; }

    [Column("evangelist_name")]
    public string? EvangelistName { get; set; }

    [Column("evangelist_email")]
    public string? EvangelistEmail { get; set; }

    [Column("session_token")]
    public string SessionToken { get; set; } = Guid.NewGuid().ToString();

    [Column("chat_transcript")]
    public string? ChatTranscript { get; set; }

    [Column("problem_severity_score")]
    public int? ProblemSeverityScore { get; set; }

    [Column("current_solutions")]
    public string? CurrentSolutions { get; set; }

    [Column("perceived_value")]
    public string? PerceivedValue { get; set; } // High, Medium, Low

    [Column("disruption_type")]
    public string? DisruptionType { get; set; } // Low-End, New-Market, Unclear

    [Column("validation_strength")]
    public string? ValidationStrength { get; set; } // Weak, Moderate, Strong

    [Column("notable_quotes")]
    public string? NotableQuotes { get; set; }

    [Column("gpt_recommendation")]
    public string? GptRecommendation { get; set; } // Proceed to MVP, Refine Problem, Not Worth Pursuing

    [Column("gpt_insight_summary")]
    public string? GptInsightSummary { get; set; }

    [Column("validation_score")]
    public decimal? ValidationScore { get; set; } // 1-10 scale

    [Column("auto_tag")]
    public string? AutoTag { get; set; } // Valid, Risky, High Potential

    [Column("session_status")]
    public string SessionStatus { get; set; } = "In Progress"; // In Progress, Completed, Abandoned

    [Required]
    [Column("phase_id")]
    public string PhaseId { get; set; } = string.Empty;

    [Required]
    [Column("response")]
    public string Response { get; set; } = string.Empty;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}