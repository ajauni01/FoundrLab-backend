namespace StartupBuilder.API.DTOs;

public class MarketAnalysisRequest
{
    public string ProblemDescription { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
}

public class ConceptMarketAnalysisRequest
{
    public string ConceptName { get; set; } = string.Empty;
    public string ConceptDescription { get; set; } = string.Empty;
    public string ProblemStatement { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
    public bool IncludeRedditResearch { get; set; } = true;
    public bool IncludeWebResearch { get; set; } = true;
    public bool IncludeComplaintAnalysis { get; set; } = true;
    public bool IncludeMarketFeasibility { get; set; } = true;
}

public class MarketAnalysisDto
{
    public int ValidationId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string TechnicalFeasibility { get; set; } = string.Empty;
    public string MarketOutlook { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public MarketAnalysisScoresDto Scores { get; set; } = new();
    public List<string> KeyFindings { get; set; } = new();
    public DateTime AnalysisDate { get; set; }
}

public class MarketAnalysisScoresDto
{
    public int ProblemUrgency { get; set; } // 1-10
    public int MarketOpportunity { get; set; } // 1-10
    public int TechnicalFeasibility { get; set; } // 1-10
    public int FounderFit { get; set; } // 1-10
    public double OverallScore { get; set; }
    
    public string GetRecommendationLabel()
    {
        return OverallScore switch
        {
            >= 8.0 => "Worth Pursuing",
            >= 6.0 => "Promising",
            >= 4.0 => "Risky",
            _ => "Not Worth"
        };
    }
    
    public string GetRecommendationColor()
    {
        return OverallScore switch
        {
            >= 8.0 => "text-green-600",
            >= 6.0 => "text-yellow-600",
            >= 4.0 => "text-orange-600",
            _ => "text-red-600"
        };
    }
}