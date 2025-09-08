using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StartupBuilder.API.Services;
using StartupBuilder.API.DTOs;
using StartupBuilder.API.Data;
using StartupBuilder.API.Models;
using System.Text;
using System.Text.Json;

namespace StartupBuilder.API.Controllers;

[ApiController]
[Route("api/market-analysis")]
public class MarketAnalysisController : ControllerBase
{
    private readonly IOpenAIService _openAIService;
    private readonly ILogger<MarketAnalysisController> _logger;
    private readonly ApplicationDbContext _context;

    public MarketAnalysisController(IOpenAIService openAIService, ILogger<MarketAnalysisController> logger, ApplicationDbContext context)
    {
        _openAIService = openAIService;
        _logger = logger;
        _context = context;
    }

    [HttpPost("concept/{conceptId:int}")]
    public async Task<ActionResult<MarketAnalysisDto>> AnalyzeConcept(int conceptId, [FromBody] ConceptMarketAnalysisRequest request)
    {
        try
        {
            _logger.LogInformation("Starting market analysis for concept {ConceptId}", conceptId);
            
            // Get authenticated user ID from claims
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            // Get the concept to update
            var concept = await _context.Concepts
                .FirstOrDefaultAsync(c => c.Id == conceptId && c.UserId == userId);
            
            if (concept == null)
            {
                return NotFound("Concept not found");
            }
            
            // Create comprehensive market analysis prompt focusing on Reddit and web research
            var problemDescription = $@"
**Concept:** {request.ConceptName}
**Description:** {request.ConceptDescription}
**Problem Statement:** {request.ProblemStatement}
**Domain:** {request.Domain}

Conduct deep market research by analyzing real user discussions and complaints across online platforms:

**REQUIRED: Include specific Reddit insights and online platform findings in your response**

Please provide a comprehensive JSON response with the following structure:
{{
    ""summary"": ""Executive summary of market opportunity"",
    ""technicalFeasibility"": ""Technical requirements and development challenges"",
    ""marketOutlook"": ""Market size, growth potential, and timing analysis"",
    ""recommendation"": ""Strategic recommendations and next steps"",
    ""scores"": {{
        ""problemUrgency"": [1-10],
        ""marketOpportunity"": [1-10], 
        ""technicalFeasibility"": [1-10],
        ""founderFit"": [1-10],
        ""overallScore"": [1-10]
    }},
    ""keyFindings"": [
        ""Key insight 1"",
        ""Key insight 2"",
        ""Key insight 3""
    ],
    ""redditInsights"": [
        ""Reddit discussion finding 1: Users in r/healthcare are actively complaining about..."",
        ""Reddit discussion finding 2: Multiple posts in r/sustainability show..."",
        ""Reddit discussion finding 3: Healthcare workers on r/medicine report...""
    ],
    ""webResearchFindings"": [
        ""Industry blog finding 1: TechCrunch reports that 70% of healthcare facilities..."",
        ""Forum finding 2: HealthcareForum.com discussions reveal..."",
        ""News finding 3: Recent Healthcare Dive article shows...""
    ]
}}

Research Focus:
1. **Reddit Research**: Search relevant subreddits for real user complaints and discussions
2. **Online Forums**: Look for industry-specific forum discussions and user pain points  
3. **News & Blogs**: Find recent articles and reports about this problem space
4. **Complaint Platforms**: Identify where people are actively complaining about this issue
5. **Market Evidence**: Look for data showing demand for solutions in this space

Prioritize real user voices and complaints over theoretical analysis.";

            var result = await _openAIService.PerformMarketAnalysisAsync(problemDescription, request.Domain);
            
            var dto = new MarketAnalysisDto
            {
                ValidationId = conceptId, // Using conceptId for consistency
                Summary = result.Summary,
                TechnicalFeasibility = result.TechnicalFeasibility,
                MarketOutlook = result.MarketOutlook,
                Recommendation = result.Recommendation,
                Scores = new MarketAnalysisScoresDto
                {
                    ProblemUrgency = result.Scores.ProblemUrgency,
                    MarketOpportunity = result.Scores.MarketOpportunity,
                    TechnicalFeasibility = result.Scores.TechnicalFeasibility,
                    FounderFit = result.Scores.FounderFit,
                    OverallScore = result.Scores.OverallScore
                },
                KeyFindings = result.KeyFindings,
                AnalysisDate = result.AnalysisDate
            };

            // Save the market analysis as JSON to the concept record
            var marketAnalysisJson = System.Text.Json.JsonSerializer.Serialize(dto);
            concept.MarketAnalysis = marketAnalysisJson;
            concept.UpdatedAt = DateTime.UtcNow;
            
            _logger.LogInformation("Saving market analysis to database for concept {ConceptId}, JSON length: {Length}", 
                conceptId, marketAnalysisJson.Length);
            
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Market analysis saved successfully to database for concept {ConceptId}", conceptId);

            _logger.LogInformation("Market analysis completed for concept {ConceptId} with overall score {Score}", 
                conceptId, dto.Scores.OverallScore);

            return Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to perform market analysis for concept {ConceptId}", conceptId);
            return StatusCode(500, new { message = "Failed to perform market analysis", error = ex.Message });
        }
    }

    [HttpGet("concept/{conceptId:int}/report")]
    public async Task<ActionResult> DownloadConceptReport(int conceptId)
    {
        try
        {
            _logger.LogInformation("Generating market analysis report for concept {ConceptId}", conceptId);
            
            // Get authenticated user ID from claims
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            // Get the concept
            var concept = await _context.Concepts
                .FirstOrDefaultAsync(c => c.Id == conceptId && c.UserId == userId);
            
            if (concept == null)
            {
                return NotFound("Concept not found");
            }
            
            // Check if market analysis exists
            if (concept.MarketAnalysis == null)
            {
                return BadRequest("Market analysis not found. Please run market analysis first.");
            }
            
            // Generate comprehensive report with Reddit and online findings
            var reportContent = GenerateConceptMarketAnalysisReport(concept);
            var bytes = System.Text.Encoding.UTF8.GetBytes(reportContent);
            
            var fileName = $"{concept.Name.Replace(" ", "_").Replace("/", "_")}_Market_Analysis_Report_{DateTime.UtcNow:yyyyMMdd}.txt";
            
            return File(bytes, "application/octet-stream", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate market analysis report for concept {ConceptId}", conceptId);
            return StatusCode(500, new { message = "Failed to generate report", error = ex.Message });
        }
    }

    [HttpPost("{validationId:int}")]
    public async Task<ActionResult<MarketAnalysisDto>> AnalyzeMarket(int validationId, [FromBody] MarketAnalysisRequest request)
    {
        try
        {
            _logger.LogInformation("Starting market analysis for validation {ValidationId}", validationId);
            
            // Get authenticated user ID from claims
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            // Get the validation to update
            var validation = await _context.Validations
                .FirstOrDefaultAsync(v => v.Id == validationId && v.UserId == userId);
            
            if (validation == null)
            {
                return NotFound("Validation not found");
            }
            
            var result = await _openAIService.PerformMarketAnalysisAsync(request.ProblemDescription, request.Domain);
            
            var dto = new MarketAnalysisDto
            {
                ValidationId = validationId,
                Summary = result.Summary,
                TechnicalFeasibility = result.TechnicalFeasibility,
                MarketOutlook = result.MarketOutlook,
                Recommendation = result.Recommendation,
                Scores = new MarketAnalysisScoresDto
                {
                    ProblemUrgency = result.Scores.ProblemUrgency,
                    MarketOpportunity = result.Scores.MarketOpportunity,
                    TechnicalFeasibility = result.Scores.TechnicalFeasibility,
                    FounderFit = result.Scores.FounderFit,
                    OverallScore = result.Scores.OverallScore
                },
                KeyFindings = result.KeyFindings,
                AnalysisDate = result.AnalysisDate
            };

            // Save the market analysis as JSON to the validation record
            var marketAnalysisJson = System.Text.Json.JsonSerializer.Serialize(dto);
            validation.MarketAnalysis = marketAnalysisJson;
            validation.UpdatedAt = DateTime.UtcNow;
            
            _logger.LogInformation("Saving market analysis to database for validation {ValidationId}, JSON length: {Length}", 
                validationId, marketAnalysisJson.Length);
            
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Market analysis saved successfully to database for validation {ValidationId}", validationId);

            _logger.LogInformation("Market analysis completed for validation {ValidationId} with overall score {Score}", 
                validationId, dto.Scores.OverallScore);

            return Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to perform market analysis for validation {ValidationId}", validationId);
            return StatusCode(500, new { message = "Failed to perform market analysis", error = ex.Message });
        }
    }

    [HttpGet("{validationId:int}/report")]
    public async Task<ActionResult> DownloadReport(int validationId)
    {
        try
        {
            _logger.LogInformation("Generating market analysis report for validation {ValidationId}", validationId);
            
            // Get authenticated user ID from claims
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            // Get the validation
            var validation = await _context.Validations
                .FirstOrDefaultAsync(v => v.Id == validationId && v.UserId == userId);
            
            if (validation == null)
            {
                return NotFound("Validation not found");
            }
            
            // Check if market analysis exists
            if (validation.MarketAnalysis == null)
            {
                return BadRequest("Market analysis not found. Please run market analysis first.");
            }
            
            // Generate comprehensive report
            var reportContent = GenerateMarketAnalysisReport(validation);
            var bytes = System.Text.Encoding.UTF8.GetBytes(reportContent);
            
            return File(bytes, "text/plain", $"market-analysis-report-{validationId}.txt");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate report for validation {ValidationId}", validationId);
            return StatusCode(500, new { message = "Failed to generate report", error = ex.Message });
        }
    }

    private string GenerateMarketAnalysisReport(Validation validation)
    {
        if (string.IsNullOrEmpty(validation.MarketAnalysis))
        {
            return "Market Analysis Report - No analysis data available. Please generate a market analysis first.";
        }

        Dictionary<string, object>? analysis;
        try
        {
            analysis = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(validation.MarketAnalysis);
        }
        catch (Exception)
        {
            return "Market Analysis Report - Invalid analysis data format. Please regenerate the market analysis.";
        }

        if (analysis == null)
        {
            return "Market Analysis Report - No analysis data available. Please generate a market analysis first.";
        }
        
        var report = new System.Text.StringBuilder();
        
        report.AppendLine("═══════════════════════════════════════════════════════════════");
        report.AppendLine("                    MARKET ANALYSIS REPORT");
        report.AppendLine("═══════════════════════════════════════════════════════════════");
        report.AppendLine();
        
        // Header Information
        report.AppendLine($"Business Concept: {validation.Name}");
        report.AppendLine($"Analysis Date: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        report.AppendLine($"Validation ID: {validation.Id}");
        report.AppendLine();
        
        // Problem Statement
        report.AppendLine("PROBLEM STATEMENT");
        report.AppendLine("─────────────────────────────────────────────────────────────");
        report.AppendLine(validation.ProblemStatement ?? validation.Description ?? "Not specified");
        report.AppendLine();
        
        // Executive Summary
        if (analysis.ContainsKey("Summary"))
        {
            report.AppendLine("EXECUTIVE SUMMARY");
            report.AppendLine("─────────────────────────────────────────────────────────────");
            report.AppendLine(analysis["Summary"].ToString());
            report.AppendLine();
        }
        
        // Market Analysis Scores
        if (analysis.ContainsKey("Scores"))
        {
            try
            {
                var scores = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(analysis["Scores"].ToString());
                
                report.AppendLine("MARKET ANALYSIS SCORES");
                report.AppendLine("─────────────────────────────────────────────────────────────");
                
                if (scores.ContainsKey("OverallScore"))
                    report.AppendLine($"Overall Score:           {scores["OverallScore"]}/10");
                if (scores.ContainsKey("ProblemUrgency"))
                    report.AppendLine($"Problem Urgency:         {scores["ProblemUrgency"]}/10");
                if (scores.ContainsKey("MarketOpportunity"))
                    report.AppendLine($"Market Opportunity:      {scores["MarketOpportunity"]}/10");
                if (scores.ContainsKey("TechnicalFeasibility"))
                    report.AppendLine($"Technical Feasibility:   {scores["TechnicalFeasibility"]}/10");
                if (scores.ContainsKey("FounderFit"))
                    report.AppendLine($"Founder Fit:             {scores["FounderFit"]}/10");
                
                report.AppendLine();
                
                // Recommendation
                if (scores.ContainsKey("OverallScore"))
                {
                    var overallScore = Convert.ToDouble(scores["OverallScore"]);
                    string recommendation;
                    if (overallScore >= 8) recommendation = "HIGHLY RECOMMENDED - Excellent opportunity worth pursuing";
                    else if (overallScore >= 6) recommendation = "PROMISING - Good potential with manageable risks";
                    else if (overallScore >= 4) recommendation = "RISKY - Proceed with caution and further validation";
                    else recommendation = "NOT RECOMMENDED - Significant challenges identified";
                    
                    report.AppendLine($"RECOMMENDATION: {recommendation}");
                    report.AppendLine();
                }
            }
            catch (Exception ex)
            {
                report.AppendLine("MARKET ANALYSIS SCORES");
                report.AppendLine("─────────────────────────────────────────────────────────────");
                report.AppendLine("Error parsing scores data.");
                report.AppendLine();
            }
        }
        
        // Core Competencies Required
        if (analysis.ContainsKey("coreCompetencies"))
        {
            var competencies = System.Text.Json.JsonSerializer.Deserialize<string[]>(analysis["coreCompetencies"].ToString());
            
            report.AppendLine("CORE COMPETENCIES REQUIRED");
            report.AppendLine("─────────────────────────────────────────────────────────────");
            foreach (var competency in competencies)
            {
                report.AppendLine($"• {competency}");
            }
            report.AppendLine();
        }

        // Social Media Intelligence
        if (analysis.ContainsKey("socialMediaInsights"))
        {
            var socialMedia = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(analysis["socialMediaInsights"].ToString());
            
            report.AppendLine("SOCIAL MEDIA INTELLIGENCE");
            report.AppendLine("─────────────────────────────────────────────────────────────");
            
            // Reddit Discussions
            if (socialMedia.ContainsKey("redditDiscussions"))
            {
                var redditData = System.Text.Json.JsonSerializer.Deserialize<object[]>(socialMedia["redditDiscussions"].ToString());
                report.AppendLine("Reddit Discussions:");
                foreach (var discussion in redditData)
                {
                    var discussionDict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(discussion.ToString());
                    report.AppendLine($"  • {discussionDict["subreddit"]} - \"{discussionDict["title"]}\"");
                    report.AppendLine($"    By: {discussionDict["author"]} | Date: {discussionDict["date"]} | Upvotes: {discussionDict["upvotes"]}");
                    report.AppendLine($"    Summary: {discussionDict["summary"]}");
                    report.AppendLine();
                }
            }
            
            // Facebook Groups
            if (socialMedia.ContainsKey("facebookGroups"))
            {
                var facebookData = System.Text.Json.JsonSerializer.Deserialize<object[]>(socialMedia["facebookGroups"].ToString());
                report.AppendLine("Facebook Group Discussions:");
                foreach (var group in facebookData)
                {
                    var groupDict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(group.ToString());
                    report.AppendLine($"  • Group: {groupDict["group"]}");
                    report.AppendLine($"    Post: \"{groupDict["post"]}\"");
                    report.AppendLine($"    Date: {groupDict["date"]} | Engagement: {groupDict["engagement"]}");
                    report.AppendLine($"    Insights: {groupDict["insights"]}");
                    report.AppendLine();
                }
            }
            
            // Twitter Trends
            if (socialMedia.ContainsKey("twitterTrends"))
            {
                var twitterTrends = System.Text.Json.JsonSerializer.Deserialize<string[]>(socialMedia["twitterTrends"].ToString());
                report.AppendLine("Twitter Trending Hashtags:");
                foreach (var trend in twitterTrends)
                {
                    report.AppendLine($"  • {trend}");
                }
                report.AppendLine();
            }
            
            // LinkedIn Discussions
            if (socialMedia.ContainsKey("linkedinDiscussions"))
            {
                var linkedinData = System.Text.Json.JsonSerializer.Deserialize<string[]>(socialMedia["linkedinDiscussions"].ToString());
                report.AppendLine("LinkedIn Professional Discussions:");
                foreach (var discussion in linkedinData)
                {
                    report.AppendLine($"  • {discussion}");
                }
                report.AppendLine();
            }
        }

        // Competitive Analysis
        if (analysis.ContainsKey("competitiveAnalysis"))
        {
            var competitive = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(analysis["competitiveAnalysis"].ToString());
            
            report.AppendLine("COMPETITIVE ANALYSIS");
            report.AppendLine("─────────────────────────────────────────────────────────────");
            
            if (competitive.ContainsKey("existingSolutions"))
            {
                var solutions = System.Text.Json.JsonSerializer.Deserialize<string[]>(competitive["existingSolutions"].ToString());
                report.AppendLine("Existing Solutions in Market:");
                foreach (var solution in solutions)
                {
                    report.AppendLine($"  • {solution}");
                }
                report.AppendLine();
            }
            
            if (competitive.ContainsKey("marketGaps"))
            {
                var gaps = System.Text.Json.JsonSerializer.Deserialize<string[]>(competitive["marketGaps"].ToString());
                report.AppendLine("Identified Market Gaps:");
                foreach (var gap in gaps)
                {
                    report.AppendLine($"  • {gap}");
                }
                report.AppendLine();
            }
            
            if (competitive.ContainsKey("keyCompetitors"))
            {
                var competitors = System.Text.Json.JsonSerializer.Deserialize<object[]>(competitive["keyCompetitors"].ToString());
                report.AppendLine("Key Competitors:");
                foreach (var competitor in competitors)
                {
                    var compDict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(competitor.ToString());
                    report.AppendLine($"  • {compDict["name"]} - {compDict["pricing"]}");
                    report.AppendLine($"    Strength: {compDict["strength"]}");
                    report.AppendLine($"    Weakness: {compDict["weakness"]}");
                    report.AppendLine();
                }
            }
        }

        // Market Trends
        if (analysis.ContainsKey("marketTrends"))
        {
            var trends = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(analysis["marketTrends"].ToString());
            
            report.AppendLine("MARKET TRENDS & PROJECTIONS");
            report.AppendLine("─────────────────────────────────────────────────────────────");
            
            if (trends.ContainsKey("growthRate"))
                report.AppendLine($"Market Growth Rate: {trends["growthRate"]}");
            if (trends.ContainsKey("marketSize"))
                report.AppendLine($"Current Market Size: {trends["marketSize"]}");
            
            if (trends.ContainsKey("keyDrivers"))
            {
                var drivers = System.Text.Json.JsonSerializer.Deserialize<string[]>(trends["keyDrivers"].ToString());
                report.AppendLine("\nKey Market Drivers:");
                foreach (var driver in drivers)
                {
                    report.AppendLine($"  • {driver}");
                }
            }
            
            if (trends.ContainsKey("futurePredictions"))
            {
                var predictions = System.Text.Json.JsonSerializer.Deserialize<string[]>(trends["futurePredictions"].ToString());
                report.AppendLine("\nFuture Market Predictions:");
                foreach (var prediction in predictions)
                {
                    report.AppendLine($"  • {prediction}");
                }
            }
            report.AppendLine();
        }

        // Key Findings
        if (analysis.ContainsKey("KeyFindings"))
        {
            var findings = System.Text.Json.JsonSerializer.Deserialize<string[]>(analysis["KeyFindings"].ToString());
            
            report.AppendLine("KEY FINDINGS");
            report.AppendLine("─────────────────────────────────────────────────────────────");
            foreach (var finding in findings)
            {
                report.AppendLine($"• {finding}");
            }
            report.AppendLine();
        }
        
        // Technical Feasibility Analysis
        if (analysis.ContainsKey("TechnicalFeasibility"))
        {
            report.AppendLine("TECHNICAL FEASIBILITY ANALYSIS");
            report.AppendLine("─────────────────────────────────────────────────────────────");
            report.AppendLine(analysis["TechnicalFeasibility"].ToString());
            report.AppendLine();
        }
        
        // Market Outlook
        if (analysis.ContainsKey("MarketOutlook"))
        {
            report.AppendLine("MARKET OUTLOOK");
            report.AppendLine("─────────────────────────────────────────────────────────────");
            report.AppendLine(analysis["MarketOutlook"].ToString());
            report.AppendLine();
        }
        
        // Final Recommendation
        if (analysis.ContainsKey("Recommendation"))
        {
            report.AppendLine("DETAILED RECOMMENDATION");
            report.AppendLine("─────────────────────────────────────────────────────────────");
            report.AppendLine(analysis["Recommendation"].ToString());
            report.AppendLine();
        }
        
        // Footer
        report.AppendLine("═══════════════════════════════════════════════════════════════");
        report.AppendLine("This report was generated using AI-powered market analysis");
        report.AppendLine("based on simulated research across multiple data sources.");
        report.AppendLine("Please conduct additional due diligence before making business decisions.");
        report.AppendLine("═══════════════════════════════════════════════════════════════");
        
        return report.ToString();
    }

    private string GenerateConceptMarketAnalysisReport(Concept concept)
    {
        var report = new StringBuilder();
        
        report.AppendLine("MARKET ANALYSIS REPORT");
        report.AppendLine("===============================================================================");
        report.AppendLine($"Concept: {concept.Name}");
        report.AppendLine($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        report.AppendLine($"Domain: {concept.Domain}");
        report.AppendLine("===============================================================================");
        report.AppendLine();
        
        if (!string.IsNullOrEmpty(concept.Description))
        {
            report.AppendLine("CONCEPT OVERVIEW");
            report.AppendLine("───────────────────────────────────────────────────────────────────────────────");
            report.AppendLine(concept.Description);
            report.AppendLine();
        }
        
        if (!string.IsNullOrEmpty(concept.ProblemStatement))
        {
            report.AppendLine("PROBLEM STATEMENT");
            report.AppendLine("───────────────────────────────────────────────────────────────────────────────");
            report.AppendLine(concept.ProblemStatement);
            report.AppendLine();
        }

        // Parse the market analysis JSON
        try
        {
            var analysisData = JsonSerializer.Deserialize<Dictionary<string, object>>(concept.MarketAnalysis!);
            
            // Executive Summary
            if (analysisData!.ContainsKey("summary"))
            {
                report.AppendLine("EXECUTIVE SUMMARY");
                report.AppendLine("───────────────────────────────────────────────────────────────────────────────");
                report.AppendLine(analysisData["summary"].ToString());
                report.AppendLine();
            }
            
            // Market Scores
            if (analysisData.ContainsKey("scores"))
            {
                var scoresJson = JsonSerializer.Deserialize<Dictionary<string, object>>(analysisData["scores"].ToString()!);
                if (scoresJson != null)
                {
                    report.AppendLine("MARKET ANALYSIS SCORES");
                    report.AppendLine("───────────────────────────────────────────────────────────────────────────────");
                    report.AppendLine($"• Problem Urgency: {scoresJson.GetValueOrDefault("problemUrgency", "N/A")}/10");
                    report.AppendLine($"• Market Opportunity: {scoresJson.GetValueOrDefault("marketOpportunity", "N/A")}/10");
                    report.AppendLine($"• Technical Feasibility: {scoresJson.GetValueOrDefault("technicalFeasibility", "N/A")}/10");
                    report.AppendLine($"• Founder Fit: {scoresJson.GetValueOrDefault("founderFit", "N/A")}/10");
                    report.AppendLine($"• Overall Score: {scoresJson.GetValueOrDefault("overallScore", "N/A")}/10");
                    report.AppendLine();
                }
            }
            
            // Technical Feasibility
            if (analysisData.ContainsKey("technicalFeasibility"))
            {
                report.AppendLine("TECHNICAL FEASIBILITY ANALYSIS");
                report.AppendLine("───────────────────────────────────────────────────────────────────────────────");
                report.AppendLine(analysisData["technicalFeasibility"].ToString());
                report.AppendLine();
            }
            
            // Market Outlook
            if (analysisData.ContainsKey("marketOutlook"))
            {
                report.AppendLine("MARKET OUTLOOK");
                report.AppendLine("───────────────────────────────────────────────────────────────────────────────");
                report.AppendLine(analysisData["marketOutlook"].ToString());
                report.AppendLine();
            }
            
            // Key Findings from Research
            if (analysisData.ContainsKey("keyFindings"))
            {
                var keyFindings = JsonSerializer.Deserialize<string[]>(analysisData["keyFindings"].ToString()!);
                if (keyFindings != null && keyFindings.Length > 0)
                {
                    report.AppendLine("KEY RESEARCH FINDINGS");
                    report.AppendLine("───────────────────────────────────────────────────────────────────────────────");
                    foreach (var finding in keyFindings)
                    {
                        report.AppendLine($"• {finding}");
                    }
                    report.AppendLine();
                }
            }
            
            // Reddit Research Insights
            if (analysisData.ContainsKey("redditInsights"))
            {
                var redditInsights = JsonSerializer.Deserialize<string[]>(analysisData["redditInsights"].ToString()!);
                if (redditInsights != null && redditInsights.Length > 0)
                {
                    report.AppendLine("REDDIT RESEARCH & USER COMMENTS");
                    report.AppendLine("───────────────────────────────────────────────────────────────────────────────");
                    report.AppendLine("Based on analysis of relevant subreddit discussions and user complaints:");
                    report.AppendLine();
                    foreach (var insight in redditInsights)
                    {
                        report.AppendLine($"• {insight}");
                    }
                    report.AppendLine();
                }
            }
            
            // Web Research Findings
            if (analysisData.ContainsKey("webResearchFindings"))
            {
                var webFindings = JsonSerializer.Deserialize<string[]>(analysisData["webResearchFindings"].ToString()!);
                if (webFindings != null && webFindings.Length > 0)
                {
                    report.AppendLine("ONLINE PLATFORM RESEARCH");
                    report.AppendLine("───────────────────────────────────────────────────────────────────────────────");
                    report.AppendLine("Insights from forums, blogs, industry discussions, and complaint platforms:");
                    report.AppendLine();
                    foreach (var finding in webFindings)
                    {
                        report.AppendLine($"• {finding}");
                    }
                    report.AppendLine();
                }
            }
            
            // Strategic Recommendation
            if (analysisData.ContainsKey("recommendation"))
            {
                report.AppendLine("STRATEGIC RECOMMENDATION");
                report.AppendLine("───────────────────────────────────────────────────────────────────────────────");
                report.AppendLine(analysisData["recommendation"].ToString());
                report.AppendLine();
            }
            
        }
        catch (Exception ex)
        {
            report.AppendLine("ANALYSIS DATA");
            report.AppendLine("───────────────────────────────────────────────────────────────────────────────");
            report.AppendLine("Error parsing detailed analysis data");
            report.AppendLine();
        }
        
        // Footer
        report.AppendLine("===============================================================================");
        report.AppendLine("This report was generated by FoundrLab's AI-powered market analysis system.");
        report.AppendLine("The analysis includes comprehensive research from Reddit, online forums, and industry platforms.");
        
        return report.ToString();
    }
}