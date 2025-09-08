namespace StartupBuilder.API.DTOs;

public class EvangelistDto
{
    public int Id { get; set; }
    public int ValidationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? BackgroundInfo { get; set; }
    public string? ExperienceLevel { get; set; }
    public string? PainPoints { get; set; }
    public string Status { get; set; } = "Not Started";
    public string ShareToken { get; set; } = string.Empty;
    public int TotalSessions { get; set; }
    public DateTime? LastInteraction { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateEvangelistDto
{
    public int ValidationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
}

public class EvangelistInteractionDto
{
    public int Id { get; set; }
    public int EvangelistId { get; set; }
    public string SessionId { get; set; } = string.Empty;
    public List<ChatMessage> ChatHistory { get; set; } = new();
    public string? FeedbackSummary { get; set; }
    public decimal? SentimentScore { get; set; }
    public List<string> KeyInsights { get; set; } = new();
    public List<string> PainPointsIdentified { get; set; } = new();
    public string? SolutionFeedback { get; set; }
    public string? WillingnessToPay { get; set; }
    public int SessionDurationMinutes { get; set; }
    public string CompletionStatus { get; set; } = "In Progress";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class ChatMessage
{
    public string Role { get; set; } = string.Empty; // "user" or "assistant"
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class EvangelistReportDto
{
    public int Id { get; set; }
    public int ValidationId { get; set; }
    public string? SynthesisSummary { get; set; }
    public ChristensenAnalysis? ChristensenAnalysis { get; set; }
    public List<string> CorePainPoints { get; set; } = new();
    public List<string> RisksAndFlags { get; set; } = new();
    public List<string> Opportunities { get; set; } = new();
    public List<string> PivotSuggestions { get; set; } = new();
    public string Recommendation { get; set; } = "Pending";
    public decimal? ConfidenceScore { get; set; }
    public int TotalEvangelists { get; set; }
    public int CompletedInteractions { get; set; }
    public decimal? AverageSentiment { get; set; }
    public DateTime GeneratedAt { get; set; }
}

public class ChristensenAnalysis
{
    public bool TargetsLowEndMarket { get; set; }
    public bool TargetsNewMarket { get; set; }
    public bool GoodEnoughForNonConsumers { get; set; }
    public bool IncumbentsIgnoringSpace { get; set; }
    public bool RoomForUpwardDisruption { get; set; }
    public string DisruptionPotential { get; set; } = "Low"; // Low, Medium, High
    public string MarketType { get; set; } = "Unknown"; // Low-end, New-market, Sustaining
    public List<string> SupportingEvidence { get; set; } = new();
}

public class ChatSessionDto
{
    public string SessionId { get; set; } = string.Empty;
    public int EvangelistId { get; set; }
    public string EvangelistName { get; set; } = string.Empty;
    public string ValidationName { get; set; } = string.Empty;
    public string ProblemDescription { get; set; } = string.Empty;
    public List<ChatMessage> Messages { get; set; } = new();
    public bool IsFirstTime { get; set; }
    public string Status { get; set; } = "Active";
}