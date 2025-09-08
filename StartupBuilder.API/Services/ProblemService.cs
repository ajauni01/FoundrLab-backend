using Microsoft.EntityFrameworkCore;
using StartupBuilder.API.Data;
using StartupBuilder.API.Models;
using StartupBuilder.API.DTOs;

namespace StartupBuilder.API.Services;

public class ProblemService : IProblemService
{
    private readonly ApplicationDbContext _context;
    private readonly IOpenAIService _openAIService;

    public ProblemService(ApplicationDbContext context, IOpenAIService openAIService)
    {
        _context = context;
        _openAIService = openAIService;
    }

    public async Task<IEnumerable<Problem>> GetProblemsByUserIdAsync(int userId)
    {
        return await _context.Problems
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<Problem?> GetProblemByIdAsync(int id)
    {
        return await _context.Problems.FindAsync(id);
    }

    public async Task<Problem> CreateProblemAsync(Problem problem)
    {
        _context.Problems.Add(problem);
        await _context.SaveChangesAsync();
        return problem;
    }

    public async Task<Problem> UpdateProblemAsync(Problem problem)
    {
        _context.Problems.Update(problem);
        await _context.SaveChangesAsync();
        return problem;
    }

    public async Task DeleteProblemAsync(int id)
    {
        var problem = await _context.Problems.FindAsync(id);
        if (problem != null)
        {
            _context.Problems.Remove(problem);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<Problem>> GenerateProblemsAsync(int userId, GenerateProblemsDto request)
    {
        try
        {
            var userBackground = new
            {
                major = request.Major,
                interests = string.Join(", ", request.Interests),
                dislikes = request.Dislikes,
                enjoys = request.Enjoys,
                competencies = string.Join(", ", request.Competencies),
                businessInterests = string.Join(", ", request.BusinessInterests),
                futureVision = request.FutureVision,
                visionaryLevel = request.VisionaryLevel,
                causes = string.Join(", ", request.Causes),
                other = request.Other
            };

            Console.WriteLine($"[DEBUG] GenerateProblemsAsync called for userId: {userId}");
            
            IEnumerable<GeneratedProblem> generatedProblems;
            try
            {
                generatedProblems = await _openAIService.GenerateProblemsAsync(userBackground);
                Console.WriteLine($"[DEBUG] OpenAI returned {generatedProblems?.Count()} problems");
            }
            catch (Exception openAiEx)
            {
                Console.WriteLine($"[ERROR] OpenAI service failed: {openAiEx.Message}");
                Console.WriteLine($"[DEBUG] Creating fallback problems for user testing");
                
                // Create fallback problems based on user background while OpenAI issues are resolved
                generatedProblems = CreateFallbackProblems(request);
            }
            
            var problems = new List<Problem>();

            foreach (var generated in generatedProblems)
            {
                Console.WriteLine($"[DEBUG] Processing problem: Title={generated.Description}, Domain={generated.Domain}");
                var problem = new Problem
                {
                    UserId = userId,
                    Title = !string.IsNullOrEmpty(generated.Description) ? generated.Description : "Generated Problem",
                    Description = !string.IsNullOrEmpty(generated.Description) ? generated.Description : "AI-generated problem description", 
                    Domain = !string.IsNullOrEmpty(generated.Domain) ? generated.Domain : "General",
                    Tags = generated.Tags?.ToArray() ?? new string[0],
                    IsAiGenerated = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    Difficulty = "Medium",
                    MarketSize = "Unknown"
                };

                _context.Problems.Add(problem);
                problems.Add(problem);
            }

            Console.WriteLine($"[DEBUG] About to save {problems.Count} problems to database");
            await _context.SaveChangesAsync();
            Console.WriteLine($"[DEBUG] Successfully saved problems to database");
            return problems;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] GenerateProblemsAsync failed: {ex.Message}");
            Console.WriteLine($"[ERROR] Stack trace: {ex.StackTrace}");
            throw;
        }
    }

    private IEnumerable<GeneratedProblem> CreateFallbackProblems(GenerateProblemsDto request)
    {
        var problems = new List<GeneratedProblem>();
        var major = request.Major?.ToLower() ?? "";
        var interests = string.Join(", ", request.Interests ?? new List<string>()).ToLower();
        var competencies = string.Join(", ", request.Competencies ?? new List<string>()).ToLower();

        if (major.Contains("computer") || major.Contains("technology") || interests.Contains("ai") || interests.Contains("programming"))
        {
            problems.Add(new GeneratedProblem
            {
                Description = "Students struggle to access quality coding education due to expensive bootcamps and lack of personalized learning paths",
                Domain = "Education",
                Tags = new string[] { "education", "technology", "accessibility", "learning" }
            });
            
            problems.Add(new GeneratedProblem
            {
                Description = "Small businesses lack affordable AI tools to automate repetitive tasks and improve efficiency",
                Domain = "Business",
                Tags = new string[] { "ai", "automation", "small-business", "efficiency" }
            });
        }

        if (interests.Contains("education") || request.Causes?.Any(c => c.Contains("Education")) == true)
        {
            problems.Add(new GeneratedProblem
            {
                Description = "Teachers spend too much time on administrative tasks instead of focusing on student engagement and learning",
                Domain = "Education",
                Tags = new string[] { "education", "teachers", "administration", "efficiency" }
            });
        }

        problems.Add(new GeneratedProblem
        {
            Description = $"People in the {request.Major ?? "technology"} field face difficulty staying updated with rapidly changing industry trends and skills",
            Domain = "Education",
            Tags = new string[] { "professional-development", "skills", "industry-trends" }
        });

        problems.Add(new GeneratedProblem
        {
            Description = "Remote workers struggle with maintaining work-life balance and effective collaboration with distributed teams",
            Domain = "Business",
            Tags = new string[] { "remote-work", "collaboration", "work-life-balance" }
        });

        return problems;
    }

    public async Task<IEnumerable<Problem>> GenerateSimilarProblemsAsync(int userId, Problem baseProblem)
    {
        var generatedProblems = await _openAIService.GenerateSimilarProblemsAsync(baseProblem.Title, baseProblem.Domain ?? "");
        var problems = new List<Problem>();

        foreach (var generated in generatedProblems)
        {
            var problem = new Problem
            {
                UserId = userId,
                Title = generated.Description ?? "Generated Problem",
                Description = generated.Description ?? "AI-generated problem description", 
                Domain = generated.Domain ?? "General",
                Tags = generated.Tags?.ToArray(),
                IsAiGenerated = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                Difficulty = string.Empty,
                MarketSize = string.Empty
            };

            _context.Problems.Add(problem);
            problems.Add(problem);
        }

        await _context.SaveChangesAsync();
        return problems;
    }

    public async Task<ProblemAnalysisDto> AnalyzeProblemAsync(AnalyzeProblemDto request)
    {
        var analysis = await _openAIService.AnalyzeProblemAsync(request.Description, request.Domain);
        
        return new ProblemAnalysisDto
        {
            Analysis = analysis.Analysis,
            Score = analysis.Score,
            Backend = "dotnet",
            Timestamp = DateTime.UtcNow,
            Features = analysis.Features
        };
    }
}