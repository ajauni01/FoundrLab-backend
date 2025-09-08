using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using StartupBuilder.API.Data;
using StartupBuilder.API.Models;
using StartupBuilder.API.DTOs;

namespace StartupBuilder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EvangelistChatController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<EvangelistChatController> _logger;
    private readonly HttpClient _httpClient;
    private readonly string _openAiApiKey;

    public EvangelistChatController(ApplicationDbContext context, ILogger<EvangelistChatController> logger, HttpClient httpClient, IConfiguration configuration)
    {
        _context = context;
        _logger = logger;
        _httpClient = httpClient;
        _openAiApiKey = configuration["OPENAI_API_KEY"] ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "";
    }

    [HttpPost("validation/{validationId:int}/create-interview-link")]
    public async Task<ActionResult<EvangelistInterviewLinkDto>> CreateInterviewLink(int validationId, [FromBody] CreateInterviewLinkRequest request)
    {
        try
        {
            // Get authenticated user ID from claims
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            // Verify validation ownership
            var validation = await _context.Validations.FirstOrDefaultAsync(v => v.Id == validationId && v.UserId == userId);
            if (validation == null)
            {
                return NotFound("Validation not found or access denied");
            }

            // Create new evangelist feedback session
            var feedback = new EvangelistFeedback
            {
                ValidationId = validationId,
                EvangelistName = request.EvangelistName,
                EvangelistEmail = request.EvangelistEmail,
                SessionToken = Guid.NewGuid().ToString(),
                SessionStatus = "In Progress",
                PhaseId = "initial",
                Response = "",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.EvangelistFeedbacks.Add(feedback);
            await _context.SaveChangesAsync();

            // Generate public interview link
            var baseUrl = Request.Headers.ContainsKey("X-Forwarded-Host") 
                ? $"https://{Request.Headers["X-Forwarded-Host"]}"
                : $"{Request.Scheme}://{Request.Host}";
            
            var interviewLink = $"{baseUrl}/evangelist-chat/{feedback.SessionToken}";

            var result = new EvangelistInterviewLinkDto
            {
                InterviewLink = interviewLink,
                SessionToken = feedback.SessionToken,
                EvangelistName = feedback.EvangelistName,
                CreatedAt = feedback.CreatedAt
            };

            _logger.LogInformation("Created interview link for validation {ValidationId}, session {SessionToken}", validationId, feedback.SessionToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating interview link for validation {ValidationId}", validationId);
            return StatusCode(500, new { message = "Failed to create interview link" });
        }
    }

    [HttpGet("session/{sessionToken}")]
    public async Task<ActionResult<EvangelistSessionDto>> GetSession(string sessionToken)
    {
        try
        {
            var feedback = await _context.EvangelistFeedbacks
                .FirstOrDefaultAsync(f => f.SessionToken == sessionToken);

            if (feedback == null)
            {
                return NotFound("Interview session not found");
            }

            var validation = await _context.Validations
                .FirstOrDefaultAsync(v => v.Id == feedback.ValidationId);

            var session = new EvangelistSessionDto
            {
                SessionToken = feedback.SessionToken,
                ValidationName = validation?.Name ?? "",
                ProblemStatement = validation?.ProblemStatement ?? "",
                EvangelistName = feedback.EvangelistName,
                SessionStatus = feedback.SessionStatus,
                ChatTranscript = feedback.ChatTranscript,
                CreatedAt = feedback.CreatedAt
            };

            return Ok(session);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting session {SessionToken}", sessionToken);
            return StatusCode(500, new { message = "Failed to get session" });
        }
    }

    [HttpPost("session/{sessionToken}/chat")]
    public async Task<ActionResult<ChatResponseDto>> ProcessChatMessage(string sessionToken, [FromBody] ChatMessageRequest request)
    {
        try
        {
            var feedback = await _context.EvangelistFeedbacks
                .FirstOrDefaultAsync(f => f.SessionToken == sessionToken);

            if (feedback == null)
            {
                return NotFound("Interview session not found");
            }

            if (feedback.SessionStatus == "Completed")
            {
                return BadRequest("Interview session has already been completed");
            }

            var validation = await _context.Validations
                .FirstOrDefaultAsync(v => v.Id == feedback.ValidationId);

            if (validation == null)
            {
                return NotFound("Validation not found");
            }

            // Update chat transcript
            var chatHistory = string.IsNullOrEmpty(feedback.ChatTranscript) ? 
                new List<EvangelistChatMessage>() : 
                JsonSerializer.Deserialize<List<EvangelistChatMessage>>(feedback.ChatTranscript) ?? new List<EvangelistChatMessage>();

            chatHistory.Add(new EvangelistChatMessage { Role = "user", Content = request.Message, Timestamp = DateTime.UtcNow });

            // Generate GPT response using Clayton Christensen's Disruption Framework
            var gptResponse = await GenerateGptResponse(validation, chatHistory, request.Message);
            
            chatHistory.Add(new EvangelistChatMessage { Role = "assistant", Content = gptResponse.Message, Timestamp = DateTime.UtcNow });

            // Update feedback record
            feedback.ChatTranscript = JsonSerializer.Serialize(chatHistory);
            feedback.UpdatedAt = DateTime.UtcNow;

            // Check if interview is complete and generate insights
            if (gptResponse.IsComplete)
            {
                await GenerateInterviewInsights(feedback, chatHistory);
                feedback.SessionStatus = "Completed";
            }

            await _context.SaveChangesAsync();

            var response = new ChatResponseDto
            {
                Message = gptResponse.Message,
                IsComplete = gptResponse.IsComplete,
                NextQuestion = gptResponse.NextQuestion
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat message for session {SessionToken}", sessionToken);
            return StatusCode(500, new { message = "Failed to process chat message" });
        }
    }

    [HttpGet("validation/{validationId:int}/feedback")]
    public async Task<ActionResult<List<EvangelistFeedbackSummaryDto>>> GetValidationFeedback(int validationId)
    {
        try
        {
            // Get authenticated user ID from claims
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            // Verify validation ownership
            var validation = await _context.Validations.FirstOrDefaultAsync(v => v.Id == validationId && v.UserId == userId);
            if (validation == null)
            {
                return NotFound("Validation not found or access denied");
            }

            var feedbacks = await _context.EvangelistFeedbacks
                .Where(f => f.ValidationId == validationId && f.SessionStatus == "Completed")
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            var summaries = feedbacks.Select(f => new EvangelistFeedbackSummaryDto
            {
                Id = f.Id,
                EvangelistName = f.EvangelistName ?? "Anonymous",
                CreatedAt = f.CreatedAt,
                ValidationScore = f.ValidationScore,
                AutoTag = f.AutoTag,
                GptRecommendation = f.GptRecommendation,
                ValidationStrength = f.ValidationStrength,
                ProblemSeverityScore = f.ProblemSeverityScore,
                DisruptionType = f.DisruptionType,
                GptInsightSummary = f.GptInsightSummary
            }).ToList();

            return Ok(summaries);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting feedback for validation {ValidationId}", validationId);
            return StatusCode(500, new { message = "Failed to get validation feedback" });
        }
    }

    [HttpPost("validation/{validationId:int}/generate-score")]
    public async Task<ActionResult<ValidationScoreDto>> GenerateValidationScore(int validationId)
    {
        try
        {
            // Get authenticated user ID from claims
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            var validation = await _context.Validations.FirstOrDefaultAsync(v => v.Id == validationId && v.UserId == userId);
            if (validation == null)
            {
                return NotFound("Validation not found or access denied");
            }

            var feedbacks = await _context.EvangelistFeedbacks
                .Where(f => f.ValidationId == validationId && f.SessionStatus == "Completed")
                .ToListAsync();

            if (!feedbacks.Any())
            {
                return BadRequest("No completed interviews found for this validation");
            }

            // Calculate aggregate scores
            var averageValidationScore = feedbacks.Where(f => f.ValidationScore.HasValue)
                .Average(f => f.ValidationScore!.Value);

            var reportingProblemCount = feedbacks.Count(f => f.ProblemSeverityScore >= 6);
            var interestedInSolutionCount = feedbacks.Count(f => f.ValidationStrength == "Strong" || f.ValidationStrength == "Moderate");

            var percentReportingProblem = (decimal)reportingProblemCount / feedbacks.Count * 100;
            var percentInterestedSolution = (decimal)interestedInSolutionCount / feedbacks.Count * 100;

            // Determine disruption type
            var disruptionTypes = feedbacks.Where(f => !string.IsNullOrEmpty(f.DisruptionType))
                .GroupBy(f => f.DisruptionType)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();

            var overallRecommendation = DetermineOverallRecommendation(averageValidationScore, percentReportingProblem, percentInterestedSolution);

            // Update validation with aggregated scores
            validation.OverallValidationScore = averageValidationScore;
            validation.EvangelistsInterviewed = feedbacks.Count;
            validation.PercentReportingProblem = percentReportingProblem;
            validation.PercentInterestedSolution = percentInterestedSolution;
            validation.DisruptionTypeAssessment = disruptionTypes?.Key;
            validation.OverallRecommendation = overallRecommendation;
            validation.ValidationStatus = GetValidationStatus(overallRecommendation);
            validation.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var result = new ValidationScoreDto
            {
                OverallValidationScore = averageValidationScore,
                EvangelistsInterviewed = feedbacks.Count,
                PercentReportingProblem = percentReportingProblem,
                PercentInterestedSolution = percentInterestedSolution,
                DisruptionType = disruptionTypes?.Key ?? "Unclear",
                OverallRecommendation = overallRecommendation,
                ValidationStatus = validation.ValidationStatus
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating validation score for validation {ValidationId}", validationId);
            return StatusCode(500, new { message = "Failed to generate validation score" });
        }
    }

    private async Task<GptResponseDto> GenerateGptResponse(Validation validation, List<EvangelistChatMessage> chatHistory, string userMessage)
    {
        try
        {
            if (string.IsNullOrEmpty(_openAiApiKey))
            {
                return new GptResponseDto { Message = "I'm sorry, but the AI service is not available right now. Please try again later.", IsComplete = false };
            }

            var currentQuestionCount = chatHistory.Count(m => m.Role == "assistant");
            var isComplete = currentQuestionCount >= 7; // After 7 questions, complete the interview

            string systemPrompt = GenerateSystemPrompt(validation, currentQuestionCount, isComplete);
            
            var messages = new List<object>
            {
                new { role = "system", content = systemPrompt }
            };

            // Add chat history (last 10 messages to keep context manageable)
            var recentHistory = chatHistory.TakeLast(10).ToList();
            foreach (var msg in recentHistory)
            {
                messages.Add(new { role = msg.Role, content = msg.Content });
            }

            var requestBody = new
            {
                model = "gpt-4o", // the newest OpenAI model is "gpt-4o" which was released May 13, 2024. do not change this unless explicitly requested by the user
                messages = messages,
                max_tokens = 500,
                temperature = 0.7
            };

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_openAiApiKey}");

            var jsonContent = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("https://api.openai.com/v1/chat/completions", content);
            
            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var gptResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
                
                var message = gptResponse.GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString() ?? "I'm sorry, I couldn't generate a response.";

                return new GptResponseDto 
                { 
                    Message = message, 
                    IsComplete = isComplete,
                    NextQuestion = isComplete ? null : GetNextQuestionNumber(currentQuestionCount + 1)
                };
            }
            else
            {
                _logger.LogError("OpenAI API error: {StatusCode}", response.StatusCode);
                return new GptResponseDto { Message = "I'm experiencing technical difficulties. Please try again.", IsComplete = false };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating GPT response");
            return new GptResponseDto { Message = "I'm sorry, there was an error. Please try again.", IsComplete = false };
        }
    }

    private string GenerateSystemPrompt(Validation validation, int currentQuestionCount, bool isComplete)
    {
        if (isComplete)
        {
            return $@"You are an early-stage startup research assistant helping validate this startup problem: '{validation.ProblemStatement}'

This interview is now complete. Please provide a brief thank you message and ask the evangelist for their name and email (optional) if not already provided. Then say goodbye professionally.

Keep your response concise and professional.";
        }

        var questions = new[]
        {
            "Hi there! I'm helping a student founder validate a startup idea and would love your insights. Can I ask you a few quick questions about a problem we're exploring? First, have you experienced this problem yourself or seen others go through it?",
            "How are you or they currently dealing with this issue?",
            "Do you feel existing solutions are too complex, expensive, or overkill for your needs?",
            "If you could wave a magic wand, what would an ideal solution look like?",
            "How painful or frustrating is this problem on a scale of 1 to 10?",
            "Would you consider trying a new product if it addressed this in a simpler way?",
            "Who do you think would benefit most from solving this problem — and why?"
        };

        if (currentQuestionCount == 0)
        {
            return $@"You are an early-stage startup research assistant helping a student founder validate this startup problem: '{validation.ProblemStatement}'

The person you are speaking to is an *evangelist* — someone who may have experienced the problem being explored.

Start the conversation with this introduction and first question: '{questions[0]}'

Keep your responses conversational and engaging. Listen to their answer and ask natural follow-up questions when appropriate before moving to the next structured question.";
        }

        var nextQuestionIndex = Math.Min(currentQuestionCount, questions.Length - 1);
        return $@"You are an early-stage startup research assistant conducting an interview about this startup problem: '{validation.ProblemStatement}'

Continue the conversation naturally. Your next structured question should be: '{questions[nextQuestionIndex]}'

Ask this question in a conversational way, and feel free to ask follow-up questions based on their previous responses. Keep the tone friendly and engaging.";
    }

    private string? GetNextQuestionNumber(int questionNumber)
    {
        return questionNumber <= 7 ? $"Question {questionNumber}/7" : null;
    }

    private async Task GenerateInterviewInsights(EvangelistFeedback feedback, List<EvangelistChatMessage> chatHistory)
    {
        try
        {
            if (string.IsNullOrEmpty(_openAiApiKey))
            {
                return;
            }

            var transcript = string.Join("\n", chatHistory.Select(m => $"{m.Role}: {m.Content}"));
            
            var systemPrompt = @"Analyze this evangelist interview transcript and extract key insights. Respond with a JSON object containing:
{
  ""problemSeverityScore"": 1-10,
  ""currentSolutions"": ""brief summary"",
  ""perceivedValue"": ""High/Medium/Low"",
  ""disruptionType"": ""Low-End/New-Market/Unclear"",
  ""validationStrength"": ""Weak/Moderate/Strong"",
  ""notableQuotes"": ""key quotes separated by semicolons"",
  ""gptRecommendation"": ""Proceed to MVP/Refine Problem/Not Worth Pursuing"",
  ""gptInsightSummary"": ""comprehensive summary"",
  ""validationScore"": 1.0-10.0,
  ""autoTag"": ""Valid/Risky/High Potential""
}";

            var requestBody = new
            {
                model = "gpt-4o", // the newest OpenAI model is "gpt-4o" which was released May 13, 2024. do not change this unless explicitly requested by the user
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = transcript }
                },
                response_format = new { type = "json_object" },
                max_tokens = 1000,
                temperature = 0.3
            };

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_openAiApiKey}");

            var jsonContent = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("https://api.openai.com/v1/chat/completions", content);
            
            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var gptResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
                
                var analysisJson = gptResponse.GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

                if (!string.IsNullOrEmpty(analysisJson))
                {
                    var analysis = JsonSerializer.Deserialize<JsonElement>(analysisJson);
                    
                    // Update feedback with insights
                    feedback.ProblemSeverityScore = analysis.TryGetProperty("problemSeverityScore", out var severity) ? severity.GetInt32() : null;
                    feedback.CurrentSolutions = analysis.TryGetProperty("currentSolutions", out var solutions) ? solutions.GetString() : null;
                    feedback.PerceivedValue = analysis.TryGetProperty("perceivedValue", out var value) ? value.GetString() : null;
                    feedback.DisruptionType = analysis.TryGetProperty("disruptionType", out var disruption) ? disruption.GetString() : null;
                    feedback.ValidationStrength = analysis.TryGetProperty("validationStrength", out var strength) ? strength.GetString() : null;
                    feedback.NotableQuotes = analysis.TryGetProperty("notableQuotes", out var quotes) ? quotes.GetString() : null;
                    feedback.GptRecommendation = analysis.TryGetProperty("gptRecommendation", out var recommendation) ? recommendation.GetString() : null;
                    feedback.GptInsightSummary = analysis.TryGetProperty("gptInsightSummary", out var summary) ? summary.GetString() : null;
                    feedback.ValidationScore = analysis.TryGetProperty("validationScore", out var score) ? score.GetDecimal() : null;
                    feedback.AutoTag = analysis.TryGetProperty("autoTag", out var tag) ? tag.GetString() : null;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating interview insights");
        }
    }

    private string DetermineOverallRecommendation(decimal averageScore, decimal percentReporting, decimal percentInterested)
    {
        if (averageScore >= 7.5m && percentReporting >= 70m && percentInterested >= 60m)
            return "Proceed to MVP";
        else if (averageScore >= 5.0m && percentReporting >= 50m)
            return "Refine Problem";
        else
            return "Discard Problem";
    }

    private string GetValidationStatus(string recommendation)
    {
        return recommendation switch
        {
            "Proceed to MVP" => "Validated",
            "Refine Problem" => "Needs Refinement",
            "Discard Problem" => "Discarded",
            _ => "In Progress"
        };
    }
}

// DTOs
public class CreateInterviewLinkRequest
{
    public string? EvangelistName { get; set; }
    public string? EvangelistEmail { get; set; }
}

public class EvangelistInterviewLinkDto
{
    public string InterviewLink { get; set; } = string.Empty;
    public string SessionToken { get; set; } = string.Empty;
    public string? EvangelistName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class EvangelistSessionDto
{
    public string SessionToken { get; set; } = string.Empty;
    public string ValidationName { get; set; } = string.Empty;
    public string ProblemStatement { get; set; } = string.Empty;
    public string? EvangelistName { get; set; }
    public string SessionStatus { get; set; } = string.Empty;
    public string? ChatTranscript { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ChatMessageRequest
{
    public string Message { get; set; } = string.Empty;
}

public class ChatResponseDto
{
    public string Message { get; set; } = string.Empty;
    public bool IsComplete { get; set; }
    public string? NextQuestion { get; set; }
}

public class EvangelistChatMessage
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class GptResponseDto
{
    public string Message { get; set; } = string.Empty;
    public bool IsComplete { get; set; }
    public string? NextQuestion { get; set; }
}

public class EvangelistFeedbackSummaryDto
{
    public int Id { get; set; }
    public string EvangelistName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public decimal? ValidationScore { get; set; }
    public string? AutoTag { get; set; }
    public string? GptRecommendation { get; set; }
    public string? ValidationStrength { get; set; }
    public int? ProblemSeverityScore { get; set; }
    public string? DisruptionType { get; set; }
    public string? GptInsightSummary { get; set; }
}

public class ValidationScoreDto
{
    public decimal OverallValidationScore { get; set; }
    public int EvangelistsInterviewed { get; set; }
    public decimal PercentReportingProblem { get; set; }
    public decimal PercentInterestedSolution { get; set; }
    public string DisruptionType { get; set; } = string.Empty;
    public string OverallRecommendation { get; set; } = string.Empty;
    public string ValidationStatus { get; set; } = string.Empty;
}