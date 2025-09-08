using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StartupBuilder.API.Models;

[Table("evangelist_interactions")]
public class EvangelistInteraction
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("evangelist_id")]
    public int EvangelistId { get; set; }

    [Required]
    [Column("session_id")]
    public string SessionId { get; set; } = Guid.NewGuid().ToString();

    [Required]
    [Column("chat_history")]
    public string ChatHistory { get; set; } = string.Empty; // JSON array of messages

    [Column("feedback_summary")]
    public string? FeedbackSummary { get; set; }

    [Column("sentiment_score")]
    public decimal? SentimentScore { get; set; }

    [Column("key_insights")]
    public string? KeyInsights { get; set; } // JSON array of insights

    [Column("pain_points_identified")]
    public string? PainPointsIdentified { get; set; } // JSON array

    [Column("solution_feedback")]
    public string? SolutionFeedback { get; set; }

    [Column("willingness_to_pay")]
    public string? WillingnessToPay { get; set; }

    // Disruption Framework Analysis Fields
    [Column("disruption_type")]
    public string? DisruptionType { get; set; } // "Low-end", "New-market", "Sustaining", "Unknown"

    [Column("non_consumption_evidence")]
    public string? NonConsumptionEvidence { get; set; } // JSON array of evidence

    [Column("overserved_customer_indicators")]
    public string? OverservedCustomerIndicators { get; set; } // JSON array

    [Column("simplicity_preferences")]
    public string? SimplicityPreferences { get; set; } // JSON object

    [Column("accessibility_barriers")]
    public string? AccessibilityBarriers { get; set; } // JSON array

    [Column("disruption_score")]
    public decimal? DisruptionScore { get; set; } // 1-10 scale

    [Column("mvp_feasibility_assessment")]
    public string? MvpFeasibilityAssessment { get; set; } // JSON object

    [Column("session_duration")]
    public int SessionDurationMinutes { get; set; }

    [Column("completion_status")]
    public string CompletionStatus { get; set; } = "In Progress"; // In Progress, Completed, Abandoned

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("EvangelistId")]
    public virtual Evangelist? Evangelist { get; set; }
}