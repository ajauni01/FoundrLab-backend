using System.Text.Json.Serialization;

namespace StartupBuilder.API.Services;

public interface IOpenAIService
{
    Task<IEnumerable<GeneratedProblem>> GenerateProblemsAsync(object userBackground);
    Task<IEnumerable<GeneratedProblem>> GenerateSimilarProblemsAsync(string description, string domain);
    Task<ProblemAnalysisResult> AnalyzeProblemAsync(string description, string domain);
    Task<MarketAnalysisResult> PerformMarketAnalysisAsync(string problemDescription, string domain);
    Task<string> GenerateResponseAsync(string prompt);
}

public class GeneratedProblem
{
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
    
    [JsonPropertyName("domain")]
    public string Domain { get; set; } = string.Empty;
    
    [JsonPropertyName("tags")]
    public string[] Tags { get; set; } = Array.Empty<string>();
}

public class ProblemAnalysisResult
{
    public string Analysis { get; set; } = string.Empty;
    public int Score { get; set; }
    public List<string> Features { get; set; } = new();
}

public class MarketAnalysisResult
{
    public string Summary { get; set; } = string.Empty;
    public string TechnicalFeasibility { get; set; } = string.Empty;
    public string MarketOutlook { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public MarketAnalysisScores Scores { get; set; } = new();
    public List<string> KeyFindings { get; set; } = new();
    public DateTime AnalysisDate { get; set; } = DateTime.UtcNow;
}

public class MarketAnalysisScores
{
    public int ProblemUrgency { get; set; } // 1-10
    public int MarketOpportunity { get; set; } // 1-10
    public int TechnicalFeasibility { get; set; } // 1-10
    public int FounderFit { get; set; } // 1-10
    public double OverallScore => (ProblemUrgency + MarketOpportunity + TechnicalFeasibility + FounderFit) / 4.0;
}