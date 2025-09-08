using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StartupBuilder.API.Models;

[Table("mvps")]
public class MVP
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("user_id")]
    public int UserId { get; set; }

    [Column("validation_id")]
    public int? ValidationId { get; set; }

    [Required]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("description")]
    public string? Description { get; set; }

    [Column("problem_statement")]
    public string? ProblemStatement { get; set; }

    [Column("value_proposition")]
    public string? ValueProposition { get; set; }

    [Column("target_customer")]
    public string? TargetCustomer { get; set; }

    [Column("competitive_advantage")]
    public string? CompetitiveAdvantage { get; set; }

    [Column("business_model")]
    public string? BusinessModel { get; set; }

    [Column("market_analysis")]
    public string? MarketAnalysis { get; set; }

    [Column("overall_validation_score")]
    public double? OverallValidationScore { get; set; }

    [Column("evangelists_interviewed")]
    public int? EvangelistsInterviewed { get; set; }

    [Column("validation_status")]
    public string? ValidationStatus { get; set; }

    [Column("overall_recommendation")]
    public string? OverallRecommendation { get; set; }

    [Column("mvp_features")]
    public string? MvpFeatures { get; set; }

    [Column("technical_requirements")]
    public string? TechnicalRequirements { get; set; }

    [Column("development_timeline")]
    public string? DevelopmentTimeline { get; set; }

    [Column("launch_strategy")]
    public string? LaunchStrategy { get; set; }

    [Column("success_metrics")]
    public string? SuccessMetrics { get; set; }

    [Column("budget_estimate")]
    public decimal? BudgetEstimate { get; set; }

    [Column("team_requirements")]
    public string? TeamRequirements { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("ValidationId")]
    public virtual Validation? Validation { get; set; }
}