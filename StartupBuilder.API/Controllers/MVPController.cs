using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using StartupBuilder.API.Data;
using StartupBuilder.API.Models;

namespace StartupBuilder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MVPController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<MVPController> _logger;

    public MVPController(ApplicationDbContext context, ILogger<MVPController> logger)
    {
        _context = context;
        _logger = logger;
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        {
            return null;
        }
        return userId;
    }

    [HttpGet]
    public async Task<ActionResult<List<MVP>>> GetMVPs()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized("User not authenticated");
            }

            _logger.LogDebug("GetMVPs - User.Identity.IsAuthenticated: {IsAuthenticated}", User.Identity?.IsAuthenticated);
            _logger.LogDebug("GetMVPs - User.Claims count: {ClaimsCount}", User.Claims.Count());
            
            foreach (var claim in User.Claims)
            {
                _logger.LogDebug("Claim: {Type} = {Value}", claim.Type, claim.Value);
            }
            
            _logger.LogDebug("Using claims user ID: {UserId}", userId);

            var mvps = await _context.MVPs
                .Where(m => m.UserId == userId)
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync();

            return Ok(mvps);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving MVPs");
            return StatusCode(500, "An error occurred while retrieving MVPs");
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<MVP>> GetMVP(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized("User not authenticated");
            }

            var mvp = await _context.MVPs
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

            if (mvp == null)
            {
                return NotFound("MVP not found");
            }

            return Ok(mvp);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving MVP with ID {MVPId}", id);
            return StatusCode(500, "An error occurred while retrieving the MVP");
        }
    }

    [HttpGet("check/{validationId}")]
    public async Task<ActionResult<bool>> CheckMVPExists(int validationId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized("User not authenticated");
            }

            var mvpExists = await _context.MVPs
                .AnyAsync(m => m.ValidationId == validationId && m.UserId == userId);

            return Ok(mvpExists);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if MVP exists for validation {ValidationId}", validationId);
            return StatusCode(500, "An error occurred while checking MVP status");
        }
    }

    [HttpPost("from-validation/{validationId}")]
    public async Task<ActionResult<MVP>> CreateMVPFromValidation(int validationId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized("User not authenticated");
            }

            // Get the validation to move to MVP
            var validation = await _context.Validations
                .FirstOrDefaultAsync(v => v.Id == validationId && v.UserId == userId);

            if (validation == null)
            {
                return NotFound("Validation not found");
            }

            // Check if MVP already exists for this validation
            var existingMvp = await _context.MVPs
                .FirstOrDefaultAsync(m => m.ValidationId == validationId && m.UserId == userId);

            if (existingMvp != null)
            {
                return Ok(existingMvp); // Return existing MVP
            }

            // Create new MVP from validation
            var mvp = new MVP
            {
                UserId = userId.Value,
                ValidationId = validationId,
                Name = validation.Name,
                Description = validation.Description,
                ProblemStatement = validation.ProblemStatement,
                ValueProposition = validation.ValueProposition,
                TargetCustomer = validation.TargetCustomer,
                CompetitiveAdvantage = validation.CompetitiveAdvantage,
                BusinessModel = validation.BusinessModel,
                MarketAnalysis = validation.MarketAnalysis,
                OverallValidationScore = validation.OverallValidationScore.HasValue ? (double?)validation.OverallValidationScore.Value : null,
                EvangelistsInterviewed = validation.EvangelistsInterviewed,
                ValidationStatus = validation.ValidationStatus,
                OverallRecommendation = validation.OverallRecommendation,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.MVPs.Add(mvp);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Created MVP {MVPId} from validation {ValidationId} for user {UserId}", 
                mvp.Id, validationId, userId);

            return Ok(mvp);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating MVP from validation {ValidationId}", validationId);
            return StatusCode(500, "An error occurred while creating the MVP");
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<MVP>> UpdateMVP(int id, [FromBody] MVP updatedMvp)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized("User not authenticated");
            }

            var mvp = await _context.MVPs
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

            if (mvp == null)
            {
                return NotFound("MVP not found");
            }

            // Update fields
            mvp.Name = updatedMvp.Name ?? mvp.Name;
            mvp.Description = updatedMvp.Description ?? mvp.Description;
            mvp.ProblemStatement = updatedMvp.ProblemStatement ?? mvp.ProblemStatement;
            mvp.ValueProposition = updatedMvp.ValueProposition ?? mvp.ValueProposition;
            mvp.TargetCustomer = updatedMvp.TargetCustomer ?? mvp.TargetCustomer;
            mvp.CompetitiveAdvantage = updatedMvp.CompetitiveAdvantage ?? mvp.CompetitiveAdvantage;
            mvp.BusinessModel = updatedMvp.BusinessModel ?? mvp.BusinessModel;
            mvp.MarketAnalysis = updatedMvp.MarketAnalysis ?? mvp.MarketAnalysis;
            mvp.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(mvp);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating MVP with ID {MVPId}", id);
            return StatusCode(500, "An error occurred while updating the MVP");
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteMVP(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized("User not authenticated");
            }

            var mvp = await _context.MVPs
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

            if (mvp == null)
            {
                return NotFound("MVP not found");
            }

            _context.MVPs.Remove(mvp);
            await _context.SaveChangesAsync();

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting MVP with ID {MVPId}", id);
            return StatusCode(500, "An error occurred while deleting the MVP");
        }
    }
}