using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using StartupBuilder.API.Services;
using StartupBuilder.API.Models;
using StartupBuilder.API.DTOs;

namespace StartupBuilder.API.Controllers;

[ApiController]
[Route("api/problems")]
public class ProblemsController : ControllerBase
{
    private readonly IProblemService _problemService;

    public ProblemsController(IProblemService problemService)
    {
        _problemService = problemService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProblemDto>>> GetProblems()
    {
        // Get authenticated user ID from claims
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        {
            return Unauthorized(new { message = "User not authenticated" });
        }

        var problems = await _problemService.GetProblemsByUserIdAsync(userId);
        var problemDtos = problems.Select(p => new ProblemDto
        {
            Id = p.Id,
            UserId = p.UserId,
            Title = p.Title,
            Description = p.Description,
            Domain = p.Domain,
            Tags = p.Tags,
            IsAiGenerated = p.IsAiGenerated,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        });

        return Ok(problemDtos);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProblemDto>> GetProblem(int id)
    {
        // Get authenticated user ID from claims
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        {
            return Unauthorized(new { message = "User not authenticated" });
        }

        var problem = await _problemService.GetProblemByIdAsync(id);
        if (problem == null || problem.UserId != userId)
        {
            return NotFound();
        }

        return Ok(new ProblemDto
        {
            Id = problem.Id,
            UserId = problem.UserId,
            Title = problem.Title,
            Description = problem.Description,
            Domain = problem.Domain,
            Tags = problem.Tags,
            IsAiGenerated = problem.IsAiGenerated,
            CreatedAt = problem.CreatedAt,
            UpdatedAt = problem.UpdatedAt
        });
    }

    [HttpPost]
    public async Task<ActionResult<ProblemDto>> CreateProblem([FromBody] CreateProblemDto request)
    {
        // Get authenticated user ID from claims
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        {
            return Unauthorized(new { message = "User not authenticated" });
        }

        var problem = new Problem
        {
            UserId = userId,
            Title = request.Title,
            Description = request.Description,
            Domain = request.Domain,
            Tags = request.Tags?.ToArray(),
            IsAiGenerated = request.IsAiGenerated,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var createdProblem = await _problemService.CreateProblemAsync(problem);

        return CreatedAtAction(nameof(GetProblem), new { id = createdProblem.Id }, new ProblemDto
        {
            Id = createdProblem.Id,
            UserId = createdProblem.UserId,
            Title = createdProblem.Title,
            Description = createdProblem.Description,
            Domain = createdProblem.Domain,
            Tags = createdProblem.Tags,
            IsAiGenerated = createdProblem.IsAiGenerated,
            CreatedAt = createdProblem.CreatedAt,
            UpdatedAt = createdProblem.UpdatedAt
        });
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ProblemDto>> UpdateProblem(int id, [FromBody] UpdateProblemDto request)
    {
        Console.WriteLine($"[DEBUG] UpdateProblem called - ID: {id}");
        Console.WriteLine($"[DEBUG] Request data: Title='{request.Title}', Description='{request.Description}', Domain='{request.Domain}'");
        
        // Get authenticated user ID from claims
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        {
            return Unauthorized(new { message = "User not authenticated" });
        }

        var existingProblem = await _problemService.GetProblemByIdAsync(id);
        Console.WriteLine($"[DEBUG] Existing problem found: {existingProblem != null}");
        
        if (existingProblem == null || existingProblem.UserId != userId)
        {
            Console.WriteLine($"[DEBUG] Problem not found or unauthorized - Problem: {existingProblem != null}, UserId match: {existingProblem?.UserId == userId}");
            return NotFound();
        }

        Console.WriteLine($"[DEBUG] Updating problem fields...");
        existingProblem.Title = request.Title;
        existingProblem.Description = request.Description;
        existingProblem.Domain = request.Domain;
        existingProblem.Tags = request.Tags?.ToArray();
        existingProblem.UpdatedAt = DateTime.UtcNow;

        Console.WriteLine($"[DEBUG] Calling UpdateProblemAsync...");
        var updatedProblem = await _problemService.UpdateProblemAsync(existingProblem);
        Console.WriteLine($"[DEBUG] Problem updated successfully - ID: {updatedProblem.Id}");

        return Ok(new ProblemDto
        {
            Id = updatedProblem.Id,
            UserId = updatedProblem.UserId,
            Title = updatedProblem.Title,
            Description = updatedProblem.Description,
            Domain = updatedProblem.Domain,
            Tags = updatedProblem.Tags,
            IsAiGenerated = updatedProblem.IsAiGenerated,
            CreatedAt = updatedProblem.CreatedAt,
            UpdatedAt = updatedProblem.UpdatedAt
        });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProblem(int id)
    {
        // Get authenticated user ID from claims
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        {
            return Unauthorized(new { message = "User not authenticated" });
        }

        var problem = await _problemService.GetProblemByIdAsync(id);
        if (problem == null || problem.UserId != userId)
        {
            return NotFound();
        }

        await _problemService.DeleteProblemAsync(id);
        return NoContent();
    }

    [HttpPost("generate")]
    public async Task<ActionResult<IEnumerable<ProblemDto>>> GenerateProblems([FromBody] GenerateProblemsDto request)
    {
        Console.WriteLine($"[DEBUG] GenerateProblems endpoint called");
        Console.WriteLine($"[DEBUG] Request body received: Major={request?.Major}, Interests={request?.Interests?.Count}");
        
        // Check model state
        if (!ModelState.IsValid)
        {
            Console.WriteLine($"[ERROR] Model validation failed:");
            foreach (var error in ModelState)
            {
                Console.WriteLine($"[ERROR] Field: {error.Key}, Errors: {string.Join(", ", error.Value.Errors.Select(e => e.ErrorMessage))}");
            }
            return BadRequest(ModelState);
        }
        
        // Get authenticated user ID from claims
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        {
            Console.WriteLine($"[ERROR] User not authenticated or invalid user ID claim: {userIdClaim}");
            return Unauthorized(new { message = "User not authenticated" });
        }
        Console.WriteLine($"[DEBUG] Authenticated user ID: {userId}");

        var problems = await _problemService.GenerateProblemsAsync(userId, request);
        var problemDtos = problems.Select(p => new ProblemDto
        {
            Id = p.Id,
            UserId = p.UserId,
            Title = p.Title,
            Description = p.Description,
            Domain = p.Domain,
            Tags = p.Tags,
            IsAiGenerated = p.IsAiGenerated,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        });

        return Ok(problemDtos);
    }

    [HttpPost("{id}/similar")]
    public async Task<ActionResult<IEnumerable<ProblemDto>>> GenerateSimilarProblems(int id)
    {
        // Get authenticated user ID from claims
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        {
            return Unauthorized(new { message = "User not authenticated" });
        }

        var baseProblem = await _problemService.GetProblemByIdAsync(id);
        if (baseProblem == null || baseProblem.UserId != userId)
        {
            return NotFound();
        }

        var problems = await _problemService.GenerateSimilarProblemsAsync(userId, baseProblem);
        var problemDtos = problems.Select(p => new ProblemDto
        {
            Id = p.Id,
            UserId = p.UserId,
            Title = p.Title,
            Description = p.Description,
            Domain = p.Domain,
            Tags = p.Tags,
            IsAiGenerated = p.IsAiGenerated,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        });

        return Ok(problemDtos);
    }

    [HttpPost("analyze")]
    public async Task<ActionResult<ProblemAnalysisDto>> AnalyzeProblem([FromBody] AnalyzeProblemDto request)
    {
        // Get authenticated user ID from claims
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        {
            return Unauthorized(new { message = "User not authenticated" });
        }

        var analysis = await _problemService.AnalyzeProblemAsync(request);
        return Ok(analysis);
    }
}