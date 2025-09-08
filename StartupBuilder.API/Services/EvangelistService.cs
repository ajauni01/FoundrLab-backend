using Microsoft.EntityFrameworkCore;
using StartupBuilder.API.Data;
using StartupBuilder.API.DTOs;
using StartupBuilder.API.Models;
using System.Text.Json;

namespace StartupBuilder.API.Services;

public class EvangelistService : IEvangelistService
{
    private readonly ApplicationDbContext _context;
    private readonly IOpenAIService _openAIService;
    private readonly IDisruptionFrameworkService _disruptionService;

    public EvangelistService(ApplicationDbContext context, IOpenAIService openAIService, IDisruptionFrameworkService disruptionService)
    {
        _context = context;
        _openAIService = openAIService;
        _disruptionService = disruptionService;
    }

    public async Task<IEnumerable<EvangelistDto>> GetEvangelistsByValidationIdAsync(int validationId)
    {
        var evangelists = await _context.Evangelists
            .Where(e => e.ValidationId == validationId)
            .Include(e => e.Interactions)
            .ToListAsync();

        return evangelists.Select(e => new EvangelistDto
        {
            Id = e.Id,
            ValidationId = e.ValidationId,
            Name = e.Name,
            Email = e.Email,
            BackgroundInfo = e.BackgroundInfo,
            ExperienceLevel = e.ExperienceLevel,
            PainPoints = e.PainPoints,
            Status = e.Status,
            ShareToken = e.ShareToken,
            TotalSessions = e.TotalSessions,
            LastInteraction = e.LastInteraction,
            CreatedAt = e.CreatedAt,
            UpdatedAt = e.UpdatedAt
        });
    }

    public async Task<EvangelistDto> CreateEvangelistAsync(CreateEvangelistDto createDto)
    {
        var evangelist = new Evangelist
        {
            ValidationId = createDto.ValidationId,
            Name = createDto.Name,
            Email = createDto.Email,
            ShareToken = Guid.NewGuid().ToString(),
            Status = "Not Started"
        };

        _context.Evangelists.Add(evangelist);
        await _context.SaveChangesAsync();

        return new EvangelistDto
        {
            Id = evangelist.Id,
            ValidationId = evangelist.ValidationId,
            Name = evangelist.Name,
            Email = evangelist.Email,
            BackgroundInfo = evangelist.BackgroundInfo,
            ExperienceLevel = evangelist.ExperienceLevel,
            PainPoints = evangelist.PainPoints,
            Status = evangelist.Status,
            ShareToken = evangelist.ShareToken,
            TotalSessions = evangelist.TotalSessions,
            LastInteraction = evangelist.LastInteraction,
            CreatedAt = evangelist.CreatedAt,
            UpdatedAt = evangelist.UpdatedAt
        };
    }

    public async Task<EvangelistDto?> GetEvangelistByTokenAsync(string token)
    {
        var evangelist = await _context.Evangelists
            .Include(e => e.Validation)
            .FirstOrDefaultAsync(e => e.ShareToken == token);

        if (evangelist == null) return null;

        return new EvangelistDto
        {
            Id = evangelist.Id,
            ValidationId = evangelist.ValidationId,
            Name = evangelist.Name,
            Email = evangelist.Email,
            BackgroundInfo = evangelist.BackgroundInfo,
            ExperienceLevel = evangelist.ExperienceLevel,
            PainPoints = evangelist.PainPoints,
            Status = evangelist.Status,
            ShareToken = evangelist.ShareToken,
            TotalSessions = evangelist.TotalSessions,
            LastInteraction = evangelist.LastInteraction,
            CreatedAt = evangelist.CreatedAt,
            UpdatedAt = evangelist.UpdatedAt
        };
    }

    public async Task<EvangelistDto> UpdateEvangelistAsync(int id, EvangelistDto evangelistDto)
    {
        var evangelist = await _context.Evangelists.FindAsync(id);
        if (evangelist == null) 
            throw new ArgumentException($"Evangelist with ID {id} not found");

        evangelist.Name = evangelistDto.Name;
        evangelist.Email = evangelistDto.Email;
        evangelist.BackgroundInfo = evangelistDto.BackgroundInfo;
        evangelist.ExperienceLevel = evangelistDto.ExperienceLevel;
        evangelist.PainPoints = evangelistDto.PainPoints;
        evangelist.Status = evangelistDto.Status;
        evangelist.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return evangelistDto;
    }

    public async Task<bool> DeleteEvangelistAsync(int id)
    {
        var evangelist = await _context.Evangelists.FindAsync(id);
        if (evangelist == null) return false;

        _context.Evangelists.Remove(evangelist);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<ChatSessionDto> StartChatSessionAsync(string token)
    {
        var evangelist = await _context.Evangelists
            .Include(e => e.Validation)
            .FirstOrDefaultAsync(e => e.ShareToken == token);

        if (evangelist == null)
            throw new ArgumentException("Invalid evangelist token");

        var sessionId = Guid.NewGuid().ToString();
        var isFirstTime = evangelist.TotalSessions == 0;

        // Create initial interaction record
        var interaction = new EvangelistInteraction
        {
            EvangelistId = evangelist.Id,
            SessionId = sessionId,
            ChatHistory = JsonSerializer.Serialize(new List<ChatMessage>()),
            CompletionStatus = "In Progress"
        };

        _context.EvangelistInteractions.Add(interaction);

        // Update evangelist
        evangelist.TotalSessions++;
        evangelist.LastInteraction = DateTime.UtcNow;
        if (evangelist.Status == "Not Started")
            evangelist.Status = "In Progress";

        await _context.SaveChangesAsync();

        return new ChatSessionDto
        {
            SessionId = sessionId,
            EvangelistId = evangelist.Id,
            EvangelistName = evangelist.Name,
            ValidationName = evangelist.Validation?.Name ?? "Unknown",
            ProblemDescription = evangelist.Validation?.Description ?? "Unknown",
            Messages = new List<ChatMessage>(),
            IsFirstTime = isFirstTime,
            Status = "Active"
        };
    }

    public async Task<ChatSessionDto> GetChatSessionAsync(string sessionId)
    {
        var interaction = await _context.EvangelistInteractions
            .Include(i => i.Evangelist)
            .ThenInclude(e => e!.Validation)
            .FirstOrDefaultAsync(i => i.SessionId == sessionId);

        if (interaction == null)
            throw new ArgumentException("Session not found");

        var messages = JsonSerializer.Deserialize<List<ChatMessage>>(interaction.ChatHistory) ?? new List<ChatMessage>();

        return new ChatSessionDto
        {
            SessionId = sessionId,
            EvangelistId = interaction.EvangelistId,
            EvangelistName = interaction.Evangelist?.Name ?? "Unknown",
            ValidationName = interaction.Evangelist?.Validation?.Name ?? "Unknown",
            ProblemDescription = interaction.Evangelist?.Validation?.Description ?? "Unknown",
            Messages = messages,
            IsFirstTime = interaction.Evangelist?.TotalSessions <= 1,
            Status = interaction.CompletionStatus == "Completed" ? "Completed" : "Active"
        };
    }

    public async Task<ChatSessionDto> UpdateChatSessionAsync(string sessionId, List<ChatMessage> messages)
    {
        var interaction = await _context.EvangelistInteractions
            .Include(i => i.Evangelist)
            .ThenInclude(e => e!.Validation)
            .FirstOrDefaultAsync(i => i.SessionId == sessionId);

        if (interaction == null)
            throw new ArgumentException("Session not found");

        interaction.ChatHistory = JsonSerializer.Serialize(messages);
        interaction.UpdatedAt = DateTime.UtcNow;

        // Update session duration
        var sessionStart = interaction.CreatedAt;
        var duration = (DateTime.UtcNow - sessionStart).TotalMinutes;
        interaction.SessionDurationMinutes = (int)Math.Round(duration);

        await _context.SaveChangesAsync();

        return new ChatSessionDto
        {
            SessionId = sessionId,
            EvangelistId = interaction.EvangelistId,
            EvangelistName = interaction.Evangelist?.Name ?? "Unknown",
            ValidationName = interaction.Evangelist?.Validation?.Name ?? "Unknown",
            ProblemDescription = interaction.Evangelist?.Validation?.Description ?? "Unknown",
            Messages = messages,
            IsFirstTime = interaction.Evangelist?.TotalSessions <= 1,
            Status = interaction.CompletionStatus == "Completed" ? "Completed" : "Active"
        };
    }

    public async Task<EvangelistInteractionDto> CompleteChatSessionAsync(string sessionId)
    {
        var interaction = await _context.EvangelistInteractions
            .Include(i => i.Evangelist)
            .FirstOrDefaultAsync(i => i.SessionId == sessionId);

        if (interaction == null)
            throw new ArgumentException("Session not found");

        var messages = JsonSerializer.Deserialize<List<ChatMessage>>(interaction.ChatHistory) ?? new List<ChatMessage>();

        // Generate AI summary of the session
        var userMessages = messages.Where(m => m.Role == "user").Select(m => m.Content);
        var feedbackText = string.Join(" ", userMessages);

        if (!string.IsNullOrEmpty(feedbackText))
        {
            try
            {
                var analysisPrompt = $@"
Please analyze this evangelist feedback and extract:
1. A brief summary of their feedback
2. Sentiment score (0.0 to 1.0, where 1.0 is very positive)
3. Key insights (up to 5 bullet points)
4. Pain points they identified
5. Their feedback on the solution
6. Their willingness to pay (if mentioned)

Feedback: {feedbackText}

Please respond in JSON format:
{{
  ""summary"": ""Brief summary"",
  ""sentiment"": 0.8,
  ""insights"": [""insight 1"", ""insight 2""],
  ""painPoints"": [""pain 1"", ""pain 2""],
  ""solutionFeedback"": ""Their thoughts on the solution"",
  ""willingnessToPay"": ""Yes/No/Maybe with details""
}}";

                var analysisResult = await _openAIService.GenerateResponseAsync(analysisPrompt);
                var analysis = JsonSerializer.Deserialize<JsonDocument>(analysisResult);

                if (analysis != null)
                {
                    interaction.FeedbackSummary = analysis.RootElement.GetProperty("summary").GetString();
                    interaction.SentimentScore = (decimal)analysis.RootElement.GetProperty("sentiment").GetDouble();
                    interaction.KeyInsights = JsonSerializer.Serialize(analysis.RootElement.GetProperty("insights"));
                    interaction.PainPointsIdentified = JsonSerializer.Serialize(analysis.RootElement.GetProperty("painPoints"));
                    interaction.SolutionFeedback = analysis.RootElement.GetProperty("solutionFeedback").GetString();
                    interaction.WillingnessToPay = analysis.RootElement.GetProperty("willingnessToPay").GetString();
                }
            }
            catch (Exception)
            {
                // Fallback if AI analysis fails
                interaction.FeedbackSummary = "Session completed - analysis pending";
            }
        }

        // Perform disruption framework analysis
        var chatHistoryText = string.Join("\n", messages.Select(m => $"{m.Role}: {m.Content}"));
        var problemStatement = interaction.Evangelist?.Validation?.Description ?? "Unknown";
        
        try
        {
            var disruptionAnalysis = await _disruptionService.AnalyzeDisruptionPotential(chatHistoryText, problemStatement);
            
            // Store disruption analysis results
            interaction.DisruptionType = disruptionAnalysis.DisruptionType;
            interaction.DisruptionScore = disruptionAnalysis.DisruptionScore;
            interaction.NonConsumptionEvidence = JsonSerializer.Serialize(disruptionAnalysis.NonConsumptionEvidence);
            interaction.OverservedCustomerIndicators = JsonSerializer.Serialize(disruptionAnalysis.OverservedCustomerIndicators);
            interaction.SimplicityPreferences = JsonSerializer.Serialize(disruptionAnalysis.SimplicityPreferences);
            interaction.AccessibilityBarriers = JsonSerializer.Serialize(disruptionAnalysis.AccessibilityBarriers);
            interaction.MvpFeasibilityAssessment = JsonSerializer.Serialize(disruptionAnalysis.MvpFeasibilityAssessment);
            
            // Update key insights with disruption insights
            var existingInsights = JsonSerializer.Deserialize<List<string>>(interaction.KeyInsights ?? "[]") ?? new List<string>();
            existingInsights.AddRange(disruptionAnalysis.KeyInsights);
            interaction.KeyInsights = JsonSerializer.Serialize(existingInsights);
        }
        catch (Exception ex)
        {
            // Log error but don't fail the completion
            interaction.KeyInsights = JsonSerializer.Serialize(new List<string> { "Disruption analysis failed - manual review required" });
        }

        interaction.CompletionStatus = "Completed";
        interaction.UpdatedAt = DateTime.UtcNow;

        // Update evangelist status
        if (interaction.Evangelist != null)
        {
            interaction.Evangelist.Status = "Completed";
            interaction.Evangelist.LastInteraction = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        var keyInsights = string.IsNullOrEmpty(interaction.KeyInsights) ? 
            new List<string>() : 
            JsonSerializer.Deserialize<List<string>>(interaction.KeyInsights) ?? new List<string>();

        var painPoints = string.IsNullOrEmpty(interaction.PainPointsIdentified) ? 
            new List<string>() : 
            JsonSerializer.Deserialize<List<string>>(interaction.PainPointsIdentified) ?? new List<string>();

        return new EvangelistInteractionDto
        {
            Id = interaction.Id,
            EvangelistId = interaction.EvangelistId,
            SessionId = interaction.SessionId,
            ChatHistory = messages,
            FeedbackSummary = interaction.FeedbackSummary,
            SentimentScore = interaction.SentimentScore,
            KeyInsights = keyInsights,
            PainPointsIdentified = painPoints,
            SolutionFeedback = interaction.SolutionFeedback,
            WillingnessToPay = interaction.WillingnessToPay,
            SessionDurationMinutes = interaction.SessionDurationMinutes,
            CompletionStatus = interaction.CompletionStatus,
            CreatedAt = interaction.CreatedAt,
            UpdatedAt = interaction.UpdatedAt
        };
    }

    public async Task<EvangelistReportDto> GenerateReportAsync(int validationId)
    {
        var validation = await _context.Validations.FindAsync(validationId);
        if (validation == null)
            throw new ArgumentException($"Validation with ID {validationId} not found");

        var evangelists = await _context.Evangelists
            .Include(e => e.Interactions)
            .Where(e => e.ValidationId == validationId)
            .ToListAsync();

        var completedInteractions = evangelists
            .SelectMany(e => e.Interactions)
            .Where(i => i.CompletionStatus == "Completed")
            .ToList();

        if (completedInteractions.Count == 0)
        {
            throw new InvalidOperationException("No completed evangelist interactions found for this validation");
        }

        // Aggregate all feedback for analysis
        var allFeedback = completedInteractions
            .Where(i => !string.IsNullOrEmpty(i.FeedbackSummary))
            .Select(i => i.FeedbackSummary)
            .ToList();

        var allInsights = completedInteractions
            .Where(i => !string.IsNullOrEmpty(i.KeyInsights))
            .SelectMany(i => JsonSerializer.Deserialize<List<string>>(i.KeyInsights!) ?? new List<string>())
            .ToList();

        var allPainPoints = completedInteractions
            .Where(i => !string.IsNullOrEmpty(i.PainPointsIdentified))
            .SelectMany(i => JsonSerializer.Deserialize<List<string>>(i.PainPointsIdentified!) ?? new List<string>())
            .ToList();

        // Generate Clayton Christensen analysis using AI
        var analysisPrompt = $@"
Analyze this startup validation feedback using Clayton Christensen's Disruptive Innovation Framework.

Startup Problem: {validation.Name}
Problem Description: {validation.Description}

Evangelist Feedback Summary:
{string.Join("\n", allFeedback)}

Key Insights:
{string.Join("\n", allInsights)}

Pain Points Identified:
{string.Join("\n", allPainPoints)}

Please analyze using Christensen's framework and provide:

1. **Market Analysis:**
   - Does this target a low-end market or new market?
   - Is the solution ""good enough"" for non-consumers?
   - Are incumbents ignoring this space?
   - Is there room for upward disruption?

2. **Synthesis Summary:** Overall assessment of evangelist feedback

3. **Core Pain Points:** Most frequently mentioned pain points

4. **Risks and Red Flags:** Potential issues or concerns

5. **Opportunities:** Market opportunities identified

6. **Pivot Suggestions:** If applicable, suggest pivots

7. **Recommendation:** Go / No-Go / Pivot with reasoning

Please respond in JSON format:
{{
  ""synthesisSummary"": ""Overall summary"",
  ""christensenAnalysis"": {{
    ""targetsLowEndMarket"": true/false,
    ""targetsNewMarket"": true/false,
    ""goodEnoughForNonConsumers"": true/false,
    ""incumbentsIgnoringSpace"": true/false,
    ""roomForUpwardDisruption"": true/false,
    ""disruptionPotential"": ""Low/Medium/High"",
    ""marketType"": ""Low-end/New-market/Sustaining"",
    ""supportingEvidence"": [""evidence 1"", ""evidence 2""]
  }},
  ""corePainPoints"": [""pain 1"", ""pain 2""],
  ""risksAndFlags"": [""risk 1"", ""risk 2""],
  ""opportunities"": [""opportunity 1"", ""opportunity 2""],
  ""pivotSuggestions"": [""suggestion 1"", ""suggestion 2""],
  ""recommendation"": ""Go/No-Go/Pivot"",
  ""confidenceScore"": 0.85
}}";

        var analysisResult = await _openAIService.GenerateResponseAsync(analysisPrompt);
        var analysis = JsonSerializer.Deserialize<JsonDocument>(analysisResult);

        if (analysis == null)
            throw new InvalidOperationException("Failed to generate analysis");

        var averageSentiment = completedInteractions
            .Where(i => i.SentimentScore.HasValue)
            .Average(i => i.SentimentScore!.Value);

        // Create or update report
        var existingReport = await _context.EvangelistReports
            .FirstOrDefaultAsync(r => r.ValidationId == validationId);

        EvangelistReport report;
        if (existingReport != null)
        {
            report = existingReport;
            report.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            report = new EvangelistReport { ValidationId = validationId };
            _context.EvangelistReports.Add(report);
        }

        // Update report with analysis
        report.SynthesisSummary = analysis.RootElement.GetProperty("synthesisSummary").GetString();
        report.ChristensenAnalysis = JsonSerializer.Serialize(analysis.RootElement.GetProperty("christensenAnalysis"));
        report.CorePainPoints = JsonSerializer.Serialize(analysis.RootElement.GetProperty("corePainPoints"));
        report.RisksAndFlags = JsonSerializer.Serialize(analysis.RootElement.GetProperty("risksAndFlags"));
        report.Opportunities = JsonSerializer.Serialize(analysis.RootElement.GetProperty("opportunities"));
        report.PivotSuggestions = JsonSerializer.Serialize(analysis.RootElement.GetProperty("pivotSuggestions"));
        report.Recommendation = analysis.RootElement.GetProperty("recommendation").GetString() ?? "Pending";
        report.ConfidenceScore = (decimal)analysis.RootElement.GetProperty("confidenceScore").GetDouble();
        report.TotalEvangelists = evangelists.Count;
        report.CompletedInteractions = completedInteractions.Count;
        report.AverageSentiment = averageSentiment;

        await _context.SaveChangesAsync();

        var christensenAnalysisObj = JsonSerializer.Deserialize<ChristensenAnalysis>(report.ChristensenAnalysis);
        var corePainPoints = JsonSerializer.Deserialize<List<string>>(report.CorePainPoints) ?? new List<string>();
        var risksAndFlags = JsonSerializer.Deserialize<List<string>>(report.RisksAndFlags) ?? new List<string>();
        var opportunities = JsonSerializer.Deserialize<List<string>>(report.Opportunities) ?? new List<string>();
        var pivotSuggestions = JsonSerializer.Deserialize<List<string>>(report.PivotSuggestions) ?? new List<string>();

        return new EvangelistReportDto
        {
            Id = report.Id,
            ValidationId = report.ValidationId,
            SynthesisSummary = report.SynthesisSummary,
            ChristensenAnalysis = christensenAnalysisObj,
            CorePainPoints = corePainPoints,
            RisksAndFlags = risksAndFlags,
            Opportunities = opportunities,
            PivotSuggestions = pivotSuggestions,
            Recommendation = report.Recommendation,
            ConfidenceScore = report.ConfidenceScore,
            TotalEvangelists = report.TotalEvangelists,
            CompletedInteractions = report.CompletedInteractions,
            AverageSentiment = report.AverageSentiment,
            GeneratedAt = report.GeneratedAt
        };
    }

    public async Task<EvangelistReportDto?> GetReportAsync(int validationId)
    {
        var report = await _context.EvangelistReports
            .FirstOrDefaultAsync(r => r.ValidationId == validationId);

        if (report == null) return null;

        var christensenAnalysisObj = string.IsNullOrEmpty(report.ChristensenAnalysis) ? 
            null : JsonSerializer.Deserialize<ChristensenAnalysis>(report.ChristensenAnalysis);
        var corePainPoints = string.IsNullOrEmpty(report.CorePainPoints) ? 
            new List<string>() : JsonSerializer.Deserialize<List<string>>(report.CorePainPoints) ?? new List<string>();
        var risksAndFlags = string.IsNullOrEmpty(report.RisksAndFlags) ? 
            new List<string>() : JsonSerializer.Deserialize<List<string>>(report.RisksAndFlags) ?? new List<string>();
        var opportunities = string.IsNullOrEmpty(report.Opportunities) ? 
            new List<string>() : JsonSerializer.Deserialize<List<string>>(report.Opportunities) ?? new List<string>();
        var pivotSuggestions = string.IsNullOrEmpty(report.PivotSuggestions) ? 
            new List<string>() : JsonSerializer.Deserialize<List<string>>(report.PivotSuggestions) ?? new List<string>();

        return new EvangelistReportDto
        {
            Id = report.Id,
            ValidationId = report.ValidationId,
            SynthesisSummary = report.SynthesisSummary,
            ChristensenAnalysis = christensenAnalysisObj,
            CorePainPoints = corePainPoints,
            RisksAndFlags = risksAndFlags,
            Opportunities = opportunities,
            PivotSuggestions = pivotSuggestions,
            Recommendation = report.Recommendation,
            ConfidenceScore = report.ConfidenceScore,
            TotalEvangelists = report.TotalEvangelists,
            CompletedInteractions = report.CompletedInteractions,
            AverageSentiment = report.AverageSentiment,
            GeneratedAt = report.GeneratedAt
        };
    }

    public async Task<byte[]> ExportReportAsDocxAsync(int validationId)
    {
        var report = await GetReportAsync(validationId);
        if (report == null)
            throw new ArgumentException($"No report found for validation {validationId}");

        var validation = await _context.Validations.FindAsync(validationId);
        if (validation == null)
            throw new ArgumentException($"Validation with ID {validationId} not found");

        // Generate DOCX content (simplified text for now)
        var content = $@"
EVANGELIST VALIDATION REPORT
===========================

Project: {validation.Name}
Generated: {report.GeneratedAt:yyyy-MM-dd HH:mm:ss}

EXECUTIVE SUMMARY
================
{report.SynthesisSummary}

CHRISTENSEN FRAMEWORK ANALYSIS
==============================
Disruption Potential: {report.ChristensenAnalysis?.DisruptionPotential ?? "Unknown"}
Market Type: {report.ChristensenAnalysis?.MarketType ?? "Unknown"}

Analysis Results:
- Targets Low-End Market: {(report.ChristensenAnalysis?.TargetsLowEndMarket == true ? "Yes" : "No")}
- Targets New Market: {(report.ChristensenAnalysis?.TargetsNewMarket == true ? "Yes" : "No")}
- Good Enough for Non-Consumers: {(report.ChristensenAnalysis?.GoodEnoughForNonConsumers == true ? "Yes" : "No")}
- Incumbents Ignoring Space: {(report.ChristensenAnalysis?.IncumbentsIgnoringSpace == true ? "Yes" : "No")}
- Room for Upward Disruption: {(report.ChristensenAnalysis?.RoomForUpwardDisruption == true ? "Yes" : "No")}

CORE PAIN POINTS
===============
{string.Join("\n", report.CorePainPoints.Select((p, i) => $"{i + 1}. {p}"))}

RISKS AND RED FLAGS
==================
{string.Join("\n", report.RisksAndFlags.Select((r, i) => $"{i + 1}. {r}"))}

OPPORTUNITIES
============
{string.Join("\n", report.Opportunities.Select((o, i) => $"{i + 1}. {o}"))}

PIVOT SUGGESTIONS
================
{string.Join("\n", report.PivotSuggestions.Select((p, i) => $"{i + 1}. {p}"))}

RECOMMENDATION
=============
{report.Recommendation}

METRICS
=======
Total Evangelists: {report.TotalEvangelists}
Completed Interactions: {report.CompletedInteractions}
Average Sentiment: {report.AverageSentiment:F2}
Confidence Score: {report.ConfidenceScore:F2}
";

        // Convert to bytes (in a real implementation, you'd use a DOCX library)
        return System.Text.Encoding.UTF8.GetBytes(content);
    }
}