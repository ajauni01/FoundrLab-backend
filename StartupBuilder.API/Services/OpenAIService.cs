using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text;

namespace StartupBuilder.API.Services;

public class OpenAIService : IOpenAIService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public OpenAIService(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? throw new InvalidOperationException("OPENAI_API_KEY environment variable is required");
        
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "StartupBuilder/1.0");
    }

    public async Task<IEnumerable<GeneratedProblem>> GenerateProblemsAsync(object userBackground)
    {
        var prompt = $@"Based on the following user background, generate 5 diverse business problems they might be uniquely positioned to solve. 

User Background:
- Academic Major: {GetProperty(userBackground, "major")}
- Personal Interests: {GetProperty(userBackground, "interests")}
- What They Dislike: {GetProperty(userBackground, "dislikes")}
- What They Enjoy: {GetProperty(userBackground, "enjoys")}
- Core Competencies: {GetProperty(userBackground, "competencies")}
- Business Interests: {GetProperty(userBackground, "businessInterests")}
- Future Vision: {GetProperty(userBackground, "futureVision")}
- Visionary Level: {GetProperty(userBackground, "visionaryLevel")}
- Causes They Care About: {GetProperty(userBackground, "causes")}
- Additional Thoughts: {GetProperty(userBackground, "other")}

Generate problems that leverage their expertise and interests. Focus on real-world problems that align with their background and passions. Return JSON in this exact format:
{{
  ""problems"": [
    {{
      ""description"": ""Problem description"",
      ""domain"": ""Technology|Education|Health|Business|Finance|E-commerce|Entertainment|FinTech|HealthTech"",
      ""tags"": [""tag1"", ""tag2"", ""tag3""]
    }}
  ]
}}";

        return await CallOpenAIAsync(prompt);
    }

    public async Task<IEnumerable<GeneratedProblem>> GenerateSimilarProblemsAsync(string description, string domain)
    {
        var prompt = $@"Generate 3 similar business problems related to: ""{description}""

The original problem is in the {domain} domain. Generate variations that address related aspects or adjacent problems in similar or complementary domains.

Return JSON in this exact format:
{{
  ""problems"": [
    {{
      ""description"": ""Problem description"",
      ""domain"": ""Technology|Education|Health|Business|Finance|E-commerce|Entertainment|FinTech|HealthTech"",
      ""tags"": [""tag1"", ""tag2"", ""tag3""]
    }}
  ]
}}";

        return await CallOpenAIAsync(prompt);
    }

    public async Task<ProblemAnalysisResult> AnalyzeProblemAsync(string description, string domain)
    {
        var prompt = $@"Analyze this business problem and provide a comprehensive assessment:

Problem: ""{description}""
Domain: {domain}

Provide analysis covering:
1. Market opportunity and potential
2. Technical complexity and feasibility
3. Competitive landscape assessment
4. Implementation challenges
5. Revenue potential

Return JSON in this exact format:
{{
  ""analysis"": ""Detailed analysis paragraph"",
  ""score"": 85,
  ""features"": [""AI analysis"", ""Market scoring"", ""Feasibility check""]
}}

Score should be 1-100 based on overall viability and potential.";

        var requestBody = new
        {
            model = "gpt-4o", // the newest OpenAI model is "gpt-4o" which was released May 13, 2024. do not change this unless explicitly requested by the user
            messages = new[]
            {
                new
                {
                    role = "system",
                    content = "You are a business analysis expert. Provide thorough, data-driven assessments of business problems and opportunities. Always respond with valid JSON."
                },
                new
                {
                    role = "user",
                    content = prompt
                }
            },
            response_format = new { type = "json_object" },
            temperature = 0.3,
            max_tokens = 1500
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var response = await _httpClient.PostAsync("https://api.openai.com/v1/chat/completions", content);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync();
            var openAIResponse = JsonSerializer.Deserialize<OpenAIResponse>(responseContent);
            
            if (openAIResponse?.Choices?.Length > 0)
            {
                var messageContent = openAIResponse.Choices[0].Message?.Content;
                if (!string.IsNullOrEmpty(messageContent))
                {
                    var analysisResponse = JsonSerializer.Deserialize<AnalysisResponse>(messageContent);
                    return new ProblemAnalysisResult
                    {
                        Analysis = analysisResponse?.Analysis ?? "Analysis not available",
                        Score = analysisResponse?.Score ?? 50,
                        Features = analysisResponse?.Features?.ToList() ?? new List<string> { "AI analysis", "Market scoring", "Feasibility check" }
                    };
                }
            }

            return new ProblemAnalysisResult
            {
                Analysis = "Unable to analyze problem at this time",
                Score = 50,
                Features = new List<string> { "AI analysis", "Market scoring", "Feasibility check" }
            };
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to analyze problem: {ex.Message}", ex);
        }
    }

    public async Task<MarketAnalysisResult> PerformMarketAnalysisAsync(string problemDescription, string domain)
    {
        var prompt = $@"You are a comprehensive startup market research analyst. Analyze the viability of this business opportunity:

Problem: ""{problemDescription}""
Domain: {domain}

Conduct deep research simulation across multiple platforms and provide detailed analysis including:

1. **Social Media Intelligence**:
   - Reddit discussions with realistic usernames, thread titles, and recent dates
   - Facebook community conversations with group names and engagement metrics
   - Twitter conversations and trending hashtags
   - LinkedIn professional discussions

2. **Competitive Landscape**:
   - Existing solutions and market gaps
   - Key competitors and their market positioning
   - Pricing models and market penetration

3. **Technical Requirements & Core Competencies**:
   - Essential technical skills needed for the solution
   - Recommended technology stack
   - Development complexity and timeline estimates
   - Core software competencies required

4. **Market Trends & Validation**:
   - Industry growth patterns and future projections
   - User acquisition strategies
   - Revenue potential and business model recommendations

5. **Comprehensive Assessment**:
   - Problem urgency and market demand
   - Technical feasibility with modern tools
   - Founder-market fit analysis
   - Investment attractiveness

Return comprehensive JSON with realistic details:
{{
  ""summary"": ""Executive summary of market opportunity and validation"",
  ""technicalFeasibility"": ""Detailed technical analysis with required competencies and technology stack"",
  ""marketOutlook"": ""5-10 year industry outlook with growth projections and trends"",
  ""recommendation"": ""Strategic recommendation with go-to-market insights"",
  ""coreCompetencies"": [""Essential skill 1"", ""Essential skill 2"", ""Essential skill 3""],
  ""socialMediaInsights"": {{
    ""redditDiscussions"": [
      {{""subreddit"": ""r/example"", ""title"": ""Realistic post title"", ""author"": ""username"", ""date"": ""2024-12-15"", ""upvotes"": 245, ""summary"": ""Discussion summary""}}
    ],
    ""facebookGroups"": [
      {{""group"": ""Group Name"", ""post"": ""Post excerpt"", ""date"": ""2024-12-14"", ""engagement"": ""15 likes, 8 comments"", ""insights"": ""Key insights""}}
    ],
    ""twitterTrends"": [""#hashtag1"", ""#hashtag2""],
    ""linkedinDiscussions"": [""Professional discussion summary""]
  }},
  ""competitiveAnalysis"": {{
    ""existingSolutions"": [""Solution 1"", ""Solution 2""],
    ""marketGaps"": [""Gap 1"", ""Gap 2""],
    ""keyCompetitors"": [
      {{""name"": ""Competitor"", ""pricing"": ""$X/month"", ""strength"": ""Main advantage"", ""weakness"": ""Key limitation""}}
    ]
  }},
  ""marketTrends"": {{
    ""growthRate"": ""X% annually"",
    ""marketSize"": ""$X billion"",
    ""keyDrivers"": [""Driver 1"", ""Driver 2""],
    ""futurePredictions"": [""Prediction 1"", ""Prediction 2""]
  }},
  ""scores"": {{
    ""problemUrgency"": 8,
    ""marketOpportunity"": 7,
    ""technicalFeasibility"": 9,
    ""founderFit"": 6
  }},
  ""keyFindings"": [""Finding 1"", ""Finding 2"", ""Finding 3"", ""Finding 4"", ""Finding 5""]
}}";

        var requestBody = new
        {
            model = "gpt-4o", // the newest OpenAI model is "gpt-4o" which was released May 13, 2024. do not change this unless explicitly requested by the user
            messages = new[]
            {
                new
                {
                    role = "system", 
                    content = "You are a senior startup market research analyst with deep expertise in evaluating business opportunities. Provide comprehensive, data-driven market analysis based on simulated research across multiple online platforms. Always respond with valid JSON."
                },
                new
                {
                    role = "user",
                    content = prompt
                }
            },
            response_format = new { type = "json_object" },
            temperature = 0.3,
            max_tokens = 2500
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var response = await _httpClient.PostAsync("https://api.openai.com/v1/chat/completions", content);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync();
            var openAIResponse = JsonSerializer.Deserialize<OpenAIResponse>(responseContent);
            
            if (openAIResponse?.Choices?.Length > 0)
            {
                var messageContent = openAIResponse.Choices[0].Message?.Content;
                if (!string.IsNullOrEmpty(messageContent))
                {
                    var marketAnalysisResponse = JsonSerializer.Deserialize<MarketAnalysisResponse>(messageContent);
                    return new MarketAnalysisResult
                    {
                        Summary = marketAnalysisResponse?.Summary ?? "Market analysis not available",
                        TechnicalFeasibility = marketAnalysisResponse?.TechnicalFeasibility ?? "Technical feasibility assessment not available",
                        MarketOutlook = marketAnalysisResponse?.MarketOutlook ?? "Market outlook not available",
                        Recommendation = marketAnalysisResponse?.Recommendation ?? "Recommendation not available",
                        Scores = new MarketAnalysisScores
                        {
                            ProblemUrgency = marketAnalysisResponse?.Scores?.ProblemUrgency ?? 5,
                            MarketOpportunity = marketAnalysisResponse?.Scores?.MarketOpportunity ?? 5,
                            TechnicalFeasibility = marketAnalysisResponse?.Scores?.TechnicalFeasibility ?? 5,
                            FounderFit = marketAnalysisResponse?.Scores?.FounderFit ?? 5
                        },
                        KeyFindings = marketAnalysisResponse?.KeyFindings?.ToList() ?? new List<string> { "Analysis in progress" },
                        AnalysisDate = DateTime.UtcNow
                    };
                }
            }

            return new MarketAnalysisResult
            {
                Summary = "Unable to complete market analysis at this time",
                TechnicalFeasibility = "Technical assessment unavailable",
                MarketOutlook = "Market outlook unavailable", 
                Recommendation = "Unable to provide recommendation",
                Scores = new MarketAnalysisScores { ProblemUrgency = 5, MarketOpportunity = 5, TechnicalFeasibility = 5, FounderFit = 5 },
                KeyFindings = new List<string> { "Analysis temporarily unavailable" },
                AnalysisDate = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to perform market analysis: {ex.Message}", ex);
        }
    }

    public async Task<string> GenerateResponseAsync(string prompt)
    {
        var requestBody = new
        {
            model = "gpt-4o", // the newest OpenAI model is "gpt-4o" which was released May 13, 2024. do not change this unless explicitly requested by the user
            messages = new[]
            {
                new { role = "user", content = prompt }
            },
            temperature = 0.7,
            max_tokens = 2000
        };

        var jsonRequest = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

        try
        {
            var response = await _httpClient.PostAsync("https://api.openai.com/v1/chat/completions", content);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"OpenAI API error: {response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var responseData = JsonSerializer.Deserialize<OpenAIResponse>(responseContent);
            
            return responseData?.Choices?[0]?.Message?.Content ?? "";
        }
        catch (Exception ex)
        {
            throw new Exception($"Error calling OpenAI API: {ex.Message}", ex);
        }
    }

    private async Task<IEnumerable<GeneratedProblem>> CallOpenAIAsync(string prompt)
    {
        Console.WriteLine($"[DEBUG] CallOpenAIAsync starting with prompt length: {prompt.Length}");
        
        var requestBody = new
        {
            model = "gpt-4o", // the newest OpenAI model is "gpt-4o" which was released May 13, 2024. do not change this unless explicitly requested by the user
            messages = new[]
            {
                new
                {
                    role = "system",
                    content = "You are a business problem generation expert. Always respond with valid JSON in the exact format requested."
                },
                new
                {
                    role = "user",
                    content = prompt
                }
            },
            response_format = new { type = "json_object" },
            temperature = 0.8,
            max_tokens = 2000
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            Console.WriteLine($"[DEBUG] Making OpenAI API request...");
            var response = await _httpClient.PostAsync("https://api.openai.com/v1/chat/completions", content);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[ERROR] OpenAI API request failed: {response.StatusCode} - {errorContent}");
                throw new HttpRequestException($"OpenAI API request failed: {response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"[DEBUG] OpenAI response received, length: {responseContent.Length}");
            
            var openAIResponse = JsonSerializer.Deserialize<OpenAIResponse>(responseContent);
            
            if (openAIResponse?.Choices?.Length > 0)
            {
                var messageContent = openAIResponse.Choices[0].Message?.Content;
                Console.WriteLine($"[DEBUG] Message content received: {messageContent?.Substring(0, Math.Min(100, messageContent?.Length ?? 0))}...");
                
                if (!string.IsNullOrEmpty(messageContent))
                {
                    try
                    {
                        var problemsResponse = JsonSerializer.Deserialize<ProblemsResponse>(messageContent);
                        var problems = problemsResponse?.Problems ?? Array.Empty<GeneratedProblem>();
                        Console.WriteLine($"[DEBUG] Successfully parsed {problems.Count()} problems from OpenAI response");
                        return problems;
                    }
                    catch (JsonException ex)
                    {
                        Console.WriteLine($"[ERROR] Failed to parse JSON response: {ex.Message}");
                        Console.WriteLine($"[ERROR] Raw content: {messageContent}");
                        return Array.Empty<GeneratedProblem>();
                    }
                }
            }

            Console.WriteLine($"[WARNING] No valid content found in OpenAI response");
            return Array.Empty<GeneratedProblem>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] CallOpenAIAsync failed: {ex.Message}");
            Console.WriteLine($"[ERROR] Stack trace: {ex.StackTrace}");
            throw new InvalidOperationException($"Failed to generate problems: {ex.Message}", ex);
        }
    }

    private static string GetProperty(object obj, string propertyName)
    {
        var property = obj.GetType().GetProperty(propertyName);
        return property?.GetValue(obj)?.ToString() ?? "";
    }

    private class OpenAIResponse
    {
        [JsonPropertyName("choices")]
        public Choice[]? Choices { get; set; }
    }

    private class Choice
    {
        [JsonPropertyName("message")]
        public Message? Message { get; set; }
    }

    private class Message
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }

    private class ProblemsResponse
    {
        [JsonPropertyName("problems")]
        public GeneratedProblem[]? Problems { get; set; }
    }

    private class AnalysisResponse
    {
        public string? Analysis { get; set; }
        public int Score { get; set; }
        public string[]? Features { get; set; }
    }

    private class MarketAnalysisResponse
    {
        [JsonPropertyName("summary")]
        public string? Summary { get; set; }
        
        [JsonPropertyName("technicalFeasibility")]
        public string? TechnicalFeasibility { get; set; }
        
        [JsonPropertyName("marketOutlook")]
        public string? MarketOutlook { get; set; }
        
        [JsonPropertyName("recommendation")]
        public string? Recommendation { get; set; }
        
        [JsonPropertyName("coreCompetencies")]
        public string[]? CoreCompetencies { get; set; }
        
        [JsonPropertyName("socialMediaInsights")]
        public SocialMediaInsightsResponse? SocialMediaInsights { get; set; }
        
        [JsonPropertyName("competitiveAnalysis")]
        public CompetitiveAnalysisResponse? CompetitiveAnalysis { get; set; }
        
        [JsonPropertyName("marketTrends")]
        public MarketTrendsResponse? MarketTrends { get; set; }
        
        [JsonPropertyName("scores")]
        public MarketAnalysisScoresResponse? Scores { get; set; }
        
        [JsonPropertyName("keyFindings")]
        public string[]? KeyFindings { get; set; }
    }

    private class SocialMediaInsightsResponse
    {
        [JsonPropertyName("redditDiscussions")]
        public RedditDiscussionResponse[]? RedditDiscussions { get; set; }
        
        [JsonPropertyName("facebookGroups")]
        public FacebookGroupResponse[]? FacebookGroups { get; set; }
        
        [JsonPropertyName("twitterTrends")]
        public string[]? TwitterTrends { get; set; }
        
        [JsonPropertyName("linkedinDiscussions")]
        public string[]? LinkedinDiscussions { get; set; }
    }

    private class RedditDiscussionResponse
    {
        [JsonPropertyName("subreddit")]
        public string? Subreddit { get; set; }
        
        [JsonPropertyName("title")]
        public string? Title { get; set; }
        
        [JsonPropertyName("author")]
        public string? Author { get; set; }
        
        [JsonPropertyName("date")]
        public string? Date { get; set; }
        
        [JsonPropertyName("upvotes")]
        public int Upvotes { get; set; }
        
        [JsonPropertyName("summary")]
        public string? Summary { get; set; }
    }

    private class FacebookGroupResponse
    {
        [JsonPropertyName("group")]
        public string? Group { get; set; }
        
        [JsonPropertyName("post")]
        public string? Post { get; set; }
        
        [JsonPropertyName("date")]
        public string? Date { get; set; }
        
        [JsonPropertyName("engagement")]
        public string? Engagement { get; set; }
        
        [JsonPropertyName("insights")]
        public string? Insights { get; set; }
    }

    private class CompetitiveAnalysisResponse
    {
        [JsonPropertyName("existingSolutions")]
        public string[]? ExistingSolutions { get; set; }
        
        [JsonPropertyName("marketGaps")]
        public string[]? MarketGaps { get; set; }
        
        [JsonPropertyName("keyCompetitors")]
        public CompetitorResponse[]? KeyCompetitors { get; set; }
    }

    private class CompetitorResponse
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
        
        [JsonPropertyName("pricing")]
        public string? Pricing { get; set; }
        
        [JsonPropertyName("strength")]
        public string? Strength { get; set; }
        
        [JsonPropertyName("weakness")]
        public string? Weakness { get; set; }
    }

    private class MarketTrendsResponse
    {
        [JsonPropertyName("growthRate")]
        public string? GrowthRate { get; set; }
        
        [JsonPropertyName("marketSize")]
        public string? MarketSize { get; set; }
        
        [JsonPropertyName("keyDrivers")]
        public string[]? KeyDrivers { get; set; }
        
        [JsonPropertyName("futurePredictions")]
        public string[]? FuturePredictions { get; set; }
    }

    private class MarketAnalysisScoresResponse
    {
        [JsonPropertyName("problemUrgency")]
        public int ProblemUrgency { get; set; }
        
        [JsonPropertyName("marketOpportunity")]
        public int MarketOpportunity { get; set; }
        
        [JsonPropertyName("technicalFeasibility")]
        public int TechnicalFeasibility { get; set; }
        
        [JsonPropertyName("founderFit")]
        public int FounderFit { get; set; }
    }
}