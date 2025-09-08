namespace StartupBuilder.API.DTOs;

public class ProblemDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Domain { get; set; }
    public string[]? Tags { get; set; }
    public bool IsAiGenerated { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateProblemDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Domain { get; set; }
    public List<string>? Tags { get; set; }
    public bool IsAiGenerated { get; set; } = false;
}

public class UpdateProblemDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Domain { get; set; }
    public List<string>? Tags { get; set; }
}

public class GenerateProblemsDto
{
    public string Major { get; set; } = string.Empty;
    public List<string> Interests { get; set; } = new();
    public string Dislikes { get; set; } = string.Empty;
    public string Enjoys { get; set; } = string.Empty;
    public List<string> Competencies { get; set; } = new();
    public List<string> BusinessInterests { get; set; } = new();
    public string FutureVision { get; set; } = string.Empty;
    public string VisionaryLevel { get; set; } = string.Empty;
    public List<string> Causes { get; set; } = new();
    public string Other { get; set; } = string.Empty;
}

public class AnalyzeProblemDto
{
    public string Description { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
}

public class ProblemAnalysisDto
{
    public string Analysis { get; set; } = string.Empty;
    public int Score { get; set; }
    public string Backend { get; set; } = "dotnet";
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public List<string> Features { get; set; } = new();
}

public class ValidationDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TargetMarket { get; set; }
    public string? PainPoints { get; set; }
    public string? ValueProp { get; set; }
    public string? Uniqueness { get; set; }
    public string? Solution { get; set; }
    public string? BusinessModel { get; set; }
    public string? TargetCustomer { get; set; }
    public string? ProblemStatement { get; set; }
    public string? ValueProposition { get; set; }
    public string? CompetitiveAdvantage { get; set; }
    public string? MarketAnalysis { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateValidationDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TargetMarket { get; set; }
    public string? PainPoints { get; set; }
    public string? ValueProp { get; set; }
    public string? Uniqueness { get; set; }
    public string? Solution { get; set; }
    public string? BusinessModel { get; set; }
    public string? TargetCustomer { get; set; }
    public string? ProblemStatement { get; set; }
    public string? ValueProposition { get; set; }
    public string? CompetitiveAdvantage { get; set; }
}

public class UpdateValidationDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TargetMarket { get; set; }
    public string? PainPoints { get; set; }
    public string? ValueProp { get; set; }
    public string? Uniqueness { get; set; }
    public string? Solution { get; set; }
    public string? BusinessModel { get; set; }
    public string? TargetCustomer { get; set; }
    public string? ProblemStatement { get; set; }
    public string? ValueProposition { get; set; }
    public string? CompetitiveAdvantage { get; set; }
}