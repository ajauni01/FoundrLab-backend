using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StartupBuilder.API.Data;
using StartupBuilder.API.Models;
using StartupBuilder.API.DTOs;
using System.Security.Claims;

namespace StartupBuilder.API.Controllers
{
    [ApiController]
    [Route("api/concepts")]
    public class ConceptsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ConceptsController> _logger;

        public ConceptsController(ApplicationDbContext context, ILogger<ConceptsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ConceptDto>>> GetConcepts()
        {
            // Get authenticated user ID from claims
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            var concepts = await _context.Concepts
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            var conceptDtos = concepts.Select(c => new ConceptDto
            {
                Id = c.Id,
                UserId = c.UserId,
                Name = c.Name,
                Description = c.Description,
                Domain = c.Domain,
                ProblemStatement = c.ProblemStatement,
                ProblemId = c.ProblemId,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            });

            return Ok(conceptDtos);
        }

        [HttpPost("from-problem/{problemId:int}")]
        public async Task<ActionResult<ConceptDto>> CreateConceptFromProblem(int problemId, [FromBody] CreateConceptFromProblemRequest? request = null)
        {
            // Get authenticated user ID from claims
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            // Get the problem
            var problem = await _context.Problems.FirstOrDefaultAsync(p => p.Id == problemId && p.UserId == userId);
            if (problem == null)
            {
                return NotFound("Problem not found");
            }

            // Create concept from problem
            var concept = new Concept
            {
                UserId = userId,
                Name = problem.Title,
                Description = problem.Description,
                Domain = problem.Domain,
                ProblemStatement = problem.Description,
                ProblemId = problemId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Concepts.Add(concept);
            await _context.SaveChangesAsync();

            var conceptDto = new ConceptDto
            {
                Id = concept.Id,
                UserId = concept.UserId,
                Name = concept.Name,
                Description = concept.Description,
                Domain = concept.Domain,
                ProblemStatement = concept.ProblemStatement,
                ProblemId = concept.ProblemId,
                CreatedAt = concept.CreatedAt,
                UpdatedAt = concept.UpdatedAt
            };

            _logger.LogInformation("Created concept {ConceptId} from problem {ProblemId} for user {UserId}", concept.Id, problemId, userId);
            return Ok(conceptDto);
        }

        [HttpPost("{conceptId:int}/move-to-validation")]
        public async Task<ActionResult<ValidationDto>> MoveConceptToValidation(int conceptId, [FromBody] MoveConceptToValidationRequest? request = null)
        {
            // Get authenticated user ID from claims
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            // Get the concept
            var concept = await _context.Concepts.FirstOrDefaultAsync(c => c.Id == conceptId && c.UserId == userId);
            if (concept == null)
            {
                return NotFound("Concept not found");
            }

            // Create validation from concept
            var validation = new Validation
            {
                UserId = userId,
                ProblemId = concept.ProblemId,
                Name = concept.Name,
                Description = concept.Description,
                ProblemStatement = concept.ProblemStatement,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Validations.Add(validation);
            
            // Remove the concept from concepts table since it's now moved to validation
            _context.Concepts.Remove(concept);
            
            await _context.SaveChangesAsync();

            var validationDto = new ValidationDto
            {
                Id = validation.Id,
                UserId = validation.UserId,
                Name = validation.Name,
                Description = validation.Description,
                ProblemStatement = validation.ProblemStatement,
                CreatedAt = validation.CreatedAt,
                UpdatedAt = validation.UpdatedAt
            };

            _logger.LogInformation("Moved concept {ConceptId} to validation {ValidationId} for user {UserId} and removed from concepts", conceptId, validation.Id, userId);
            return Ok(validationDto);
        }

        [HttpDelete("{conceptId:int}")]
        public async Task<ActionResult> DeleteConcept(int conceptId)
        {
            // Get authenticated user ID from claims
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            var concept = await _context.Concepts.FirstOrDefaultAsync(c => c.Id == conceptId && c.UserId == userId);
            if (concept == null)
            {
                return NotFound("Concept not found");
            }

            _context.Concepts.Remove(concept);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Deleted concept {ConceptId} for user {UserId}", conceptId, userId);
            return NoContent();
        }
    }
}