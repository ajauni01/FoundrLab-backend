using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StartupBuilder.API.Models;

[Table("validations")]
public class Validation
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("user_id")]
    public int UserId { get; set; }

    [Column("problem_id")]
    public int? ProblemId { get; set; }

    [Required]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("description")]
    public string? Description { get; set; }

    [Column("problem_statement")]
    public string? ProblemStatement { get; set; }

    [Column("target_customer")]
    public string? TargetCustomer { get; set; }

    [Column("value_proposition")]
    public string? ValueProposition { get; set; }

    [Column("solution")]
    public string? Solution { get; set; }

    [Column("team_credibility")]
    public string? TeamCredibility { get; set; }

    [Column("market_analysis")]
    public string? MarketAnalysis { get; set; }

    [Column("competitive_advantage")]
    public string? CompetitiveAdvantage { get; set; }

    [Column("business_model")]
    public string? BusinessModel { get; set; }

    [Column("tags")]
    public string[]? Tags { get; set; }

    // Validation scoring fields
    [Column("overall_validation_score")]
    public decimal? OverallValidationScore { get; set; }

    [Column("evangelists_interviewed")]
    public int EvangelistsInterviewed { get; set; } = 0;

    [Column("percent_reporting_problem")]
    public decimal? PercentReportingProblem { get; set; }

    [Column("percent_interested_solution")]
    public decimal? PercentInterestedSolution { get; set; }

    [Column("disruption_type_assessment")]
    public string? DisruptionTypeAssessment { get; set; } // Low-End, New-Market, Sustaining

    [Column("overall_recommendation")]
    public string? OverallRecommendation { get; set; } // Proceed to MVP, Refine Problem, Discard Problem

    [Column("validation_status")]
    public string ValidationStatus { get; set; } = "In Progress"; // In Progress, Validated, Needs Refinement, Discarded

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Legacy properties for backward compatibility
    [NotMapped]
    public string? TargetMarket => TargetCustomer;

    [NotMapped]
    public string? PainPoints => ProblemStatement;

    [NotMapped]
    public string? ValueProp => ValueProposition;

    [NotMapped]
    public string? Uniqueness => CompetitiveAdvantage;
}