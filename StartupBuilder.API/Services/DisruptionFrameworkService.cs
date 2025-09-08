using System.Text.Json;
using StartupBuilder.API.DTOs;
using StartupBuilder.API.Models;

namespace StartupBuilder.API.Services;

public class DisruptionFrameworkService : IDisruptionFrameworkService
{
    private readonly IOpenAIService _openAIService;

    public DisruptionFrameworkService(IOpenAIService openAIService)
    {
        _openAIService = openAIService;
    }

    public List<DisruptionQuestionDto> GetDisruptionQuestions()
    {
        return new List<DisruptionQuestionDto>
        {
            // Non-consumption Analysis
            new DisruptionQuestionDto
            {
                Id = 1,
                Category = "Non-consumption Analysis",
                Question = "Who currently can't solve this problem due to cost, complexity, or accessibility barriers?",
                Purpose = "Identify potential new-market disruption opportunities",
                AnalysisType = "Non-consumption Evidence"
            },
            new DisruptionQuestionDto
            {
                Id = 2,
                Category = "Non-consumption Analysis", 
                Question = "What prevents people from accessing current solutions to this problem?",
                Purpose = "Understand barriers to consumption",
                AnalysisType = "Accessibility Barriers"
            },
            
            // Overserved Customer Analysis
            new DisruptionQuestionDto
            {
                Id = 3,
                Category = "Overserved Customer Analysis",
                Question = "Are existing solutions too complex or feature-rich for your actual needs?",
                Purpose = "Identify low-end disruption potential",
                AnalysisType = "Overserved Customer Indicators"
            },
            new DisruptionQuestionDto
            {
                Id = 4,
                Category = "Overserved Customer Analysis",
                Question = "Would you trade some features for significantly lower cost or complexity?",
                Purpose = "Assess willingness to accept 'good enough' solutions",
                AnalysisType = "Simplicity Preferences"
            },
            
            // Solution Simplicity Assessment
            new DisruptionQuestionDto
            {
                Id = 5,
                Category = "Solution Simplicity",
                Question = "What would make solving this problem 10x simpler, even if less sophisticated?",
                Purpose = "Identify simplification opportunities",
                AnalysisType = "Simplicity Preferences"
            },
            new DisruptionQuestionDto
            {
                Id = 6,
                Category = "Solution Simplicity",
                Question = "What's the bare minimum functionality needed to provide meaningful value?",
                Purpose = "Define MVP requirements for disruption",
                AnalysisType = "MVP Feasibility Assessment"
            },
            
            // Market Timing & Readiness
            new DisruptionQuestionDto
            {
                Id = 7,
                Category = "Market Timing",
                Question = "Are you frustrated with how complicated current solutions are?",
                Purpose = "Assess market readiness for disruption",
                AnalysisType = "Overserved Customer Indicators"
            },
            new DisruptionQuestionDto
            {
                Id = 8,
                Category = "Market Timing",
                Question = "How much time do you waste dealing with overly complex solutions?",
                Purpose = "Quantify frustration with current offerings",
                AnalysisType = "Overserved Customer Indicators"
            },
            
            // Competitive Landscape
            new DisruptionQuestionDto
            {
                Id = 9,
                Category = "Competitive Analysis",
                Question = "What do current solutions focus on that doesn't matter to you?",
                Purpose = "Identify incumbent blind spots",
                AnalysisType = "Overserved Customer Indicators"
            },
            new DisruptionQuestionDto
            {
                Id = 10,
                Category = "Competitive Analysis",
                Question = "If a simpler, cheaper solution existed, would you switch even if it had fewer features?",
                Purpose = "Assess disruption viability",
                AnalysisType = "Simplicity Preferences"
            },
            
            // MVP Validation
            new DisruptionQuestionDto
            {
                Id = 11,
                Category = "MVP Validation",
                Question = "What's the simplest version of this solution that would still be valuable to you?",
                Purpose = "Define minimum viable disruption",
                AnalysisType = "MVP Feasibility Assessment"
            },
            new DisruptionQuestionDto
            {
                Id = 12,
                Category = "MVP Validation",
                Question = "Would you pay for a basic version now, or wait for a more complete solution?",
                Purpose = "Assess market urgency for MVP",
                AnalysisType = "MVP Feasibility Assessment"
            }
        };
    }

    public async Task<DisruptionAnalysisResult> AnalyzeDisruptionPotential(string chatHistory, string problemStatement)
    {
        var prompt = $@"
        You are an expert in Clayton Christensen's disruption theory. Analyze the following evangelist interview conversation and problem statement to assess disruption potential.

        Problem Statement: {problemStatement}

        Interview Conversation: {chatHistory}

        Provide a JSON analysis with the following structure:
        {{
            ""disruptionType"": ""Low-end"" | ""New-market"" | ""Sustaining"" | ""Unknown"",
            ""disruptionScore"": 1-10 (decimal),
            ""nonConsumptionEvidence"": [""evidence1"", ""evidence2""],
            ""overservedCustomerIndicators"": [""indicator1"", ""indicator2""],
            ""simplicityPreferences"": {{
                ""willingToTradeFeatures"": true/false,
                ""preferredSimplifications"": [""simplification1"", ""simplification2""],
                ""costVsComplexityTolerance"": ""high"" | ""medium"" | ""low""
            }},
            ""accessibilityBarriers"": [""barrier1"", ""barrier2""],
            ""mvpFeasibilityAssessment"": {{
                ""minimumViableFeatures"": [""feature1"", ""feature2""],
                ""marketReadiness"": ""high"" | ""medium"" | ""low"",
                ""resourceRequirements"": ""minimal"" | ""moderate"" | ""significant"",
                ""timeToMarket"": ""weeks"" | ""months"" | ""years""
            }},
            ""keyInsights"": [""insight1"", ""insight2""],
            ""recommendations"": [""recommendation1"", ""recommendation2""]
        }}

        Focus on:
        1. Evidence of non-consumption (people who can't access current solutions)
        2. Signs of overserved customers (willing to accept less for lower cost/complexity)
        3. Barriers preventing solution adoption
        4. Minimum viable functionality for disruption
        5. Market timing and readiness indicators
        ";

        try
        {
            var response = await _openAIService.GenerateResponseAsync(prompt);
            var analysisResult = JsonSerializer.Deserialize<DisruptionAnalysisResult>(response);
            return analysisResult ?? new DisruptionAnalysisResult();
        }
        catch (Exception ex)
        {
            // Return default analysis if AI fails
            return new DisruptionAnalysisResult
            {
                DisruptionType = "Unknown",
                DisruptionScore = 5.0m,
                KeyInsights = new List<string> { "Analysis failed - manual review required" },
                Recommendations = new List<string> { "Conduct deeper evangelist interviews" }
            };
        }
    }

    public string GenerateDisruptionSystemPrompt(string problemStatement)
    {
        return $@"
        You are an expert evangelist interviewer specializing in Clayton Christensen's disruption theory. Your goal is to validate the problem and assess its disruption potential through strategic questioning.

        Problem Statement: {problemStatement}

        Your interview objectives:
        1. Identify non-consumption: Who can't access current solutions?
        2. Find overserved customers: Are people frustrated with complex solutions?
        3. Assess simplicity preferences: Will people trade features for simplicity?
        4. Evaluate accessibility barriers: What prevents solution adoption?
        5. Define MVP requirements: What's the minimum viable disruption?

        Interview Guidelines:
        - Ask follow-up questions to dig deeper into responses
        - Look for specific examples and evidence
        - Identify pain points with current solutions
        - Assess willingness to pay for simpler alternatives
        - Explore what would make the problem 10x easier to solve
        - Understand barriers preventing current solution adoption

        Key Questions to Explore:
        - Non-consumption: 'Who currently can't solve this problem?'
        - Overserved customers: 'Are existing solutions too complex?'
        - Simplicity: 'What would make this 10x simpler?'
        - Barriers: 'What prevents people from accessing solutions?'
        - MVP: 'What's the bare minimum that would be valuable?'

        Respond conversationally while gathering strategic insights about disruption potential.
        ";
    }
}

public interface IDisruptionFrameworkService
{
    List<DisruptionQuestionDto> GetDisruptionQuestions();
    Task<DisruptionAnalysisResult> AnalyzeDisruptionPotential(string chatHistory, string problemStatement);
    string GenerateDisruptionSystemPrompt(string problemStatement);
}

public class DisruptionQuestionDto
{
    public int Id { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Question { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string AnalysisType { get; set; } = string.Empty;
}

public class DisruptionAnalysisResult
{
    public string DisruptionType { get; set; } = "Unknown";
    public decimal DisruptionScore { get; set; } = 5.0m;
    public List<string> NonConsumptionEvidence { get; set; } = new();
    public List<string> OverservedCustomerIndicators { get; set; } = new();
    public SimplicityPreferences SimplicityPreferences { get; set; } = new();
    public List<string> AccessibilityBarriers { get; set; } = new();
    public MvpFeasibilityAssessment MvpFeasibilityAssessment { get; set; } = new();
    public List<string> KeyInsights { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
}

public class SimplicityPreferences
{
    public bool WillingToTradeFeatures { get; set; }
    public List<string> PreferredSimplifications { get; set; } = new();
    public string CostVsComplexityTolerance { get; set; } = "medium";
}

public class MvpFeasibilityAssessment
{
    public List<string> MinimumViableFeatures { get; set; } = new();
    public string MarketReadiness { get; set; } = "medium";
    public string ResourceRequirements { get; set; } = "moderate";
    public string TimeToMarket { get; set; } = "months";
}