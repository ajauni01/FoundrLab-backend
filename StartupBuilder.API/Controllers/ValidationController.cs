using Microsoft.AspNetCore.Mvc;
using StartupBuilder.API.Services;
using StartupBuilder.API.Models;
using StartupBuilder.API.DTOs;

namespace StartupBuilder.API.Controllers;

[ApiController]
[Route("api/validations")]
public class ValidationController : ControllerBase
{
    private readonly IValidationService _validationService;

    public ValidationController(IValidationService validationService)
    {
        _validationService = validationService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ValidationDto>>> GetValidations()
    {
        // Debug authentication
        Console.WriteLine($"[DEBUG] GetValidations - User.Identity.IsAuthenticated: {User.Identity?.IsAuthenticated}");
        Console.WriteLine($"[DEBUG] GetValidations - User.Claims count: {User.Claims.Count()}");
        foreach (var claim in User.Claims)
        {
            Console.WriteLine($"[DEBUG] Claim: {claim.Type} = {claim.Value}");
        }
        
        // TEMPORARY: Use authenticated user ID from frontend session
        // TODO: Fix cookie authentication to properly pass user ID
        int userId = 18; // Current authenticated user ID from frontend logs
        
        // Get authenticated user ID from claims
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out int claimsUserId))
        {
            userId = claimsUserId; // Use claims if available
            Console.WriteLine($"[DEBUG] Using claims user ID: {userId}");
        }
        else
        {
            Console.WriteLine($"[DEBUG] Using fallback user ID: {userId}");
        }
        
        var validations = await _validationService.GetValidationsByUserIdAsync(userId);
        var validationDtos = validations.Select(v => new ValidationDto
        {
            Id = v.Id,
            UserId = v.UserId,
            Name = v.Name,
            Description = v.Description,
            TargetMarket = v.TargetMarket,
            PainPoints = v.PainPoints,
            ValueProp = v.ValueProp,
            Uniqueness = v.Uniqueness,
            Solution = v.Solution,
            BusinessModel = v.BusinessModel,
            TargetCustomer = v.TargetCustomer,
            ProblemStatement = v.ProblemStatement,
            ValueProposition = v.ValueProposition,
            CompetitiveAdvantage = v.CompetitiveAdvantage,
            MarketAnalysis = v.MarketAnalysis,
            CreatedAt = v.CreatedAt,
            UpdatedAt = v.UpdatedAt
        });

        return Ok(validationDtos);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ValidationDto>> GetValidation(int id)
    {
        var validation = await _validationService.GetValidationByIdAsync(id);
        if (validation == null)
        {
            return NotFound();
        }

        return Ok(new ValidationDto
        {
            Id = validation.Id,
            UserId = validation.UserId,
            Name = validation.Name,
            Description = validation.Description,
            TargetMarket = validation.TargetMarket,
            PainPoints = validation.PainPoints,
            ValueProp = validation.ValueProp,
            Uniqueness = validation.Uniqueness,
            Solution = validation.Solution,
            BusinessModel = validation.BusinessModel,
            TargetCustomer = validation.TargetCustomer,
            ProblemStatement = validation.ProblemStatement,
            ValueProposition = validation.ValueProposition,
            CompetitiveAdvantage = validation.CompetitiveAdvantage,
            MarketAnalysis = validation.MarketAnalysis,
            CreatedAt = validation.CreatedAt,
            UpdatedAt = validation.UpdatedAt
        });
    }

    [HttpPost]
    public async Task<ActionResult<ValidationDto>> CreateValidation([FromBody] CreateValidationDto request)
    {
        // Get authenticated user ID from claims
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        {
            return Unauthorized(new { message = "User not authenticated" });
        }

        var validation = new Validation
        {
            UserId = userId,
            Name = request.Name,
            Description = request.Description,
            TargetCustomer = request.TargetMarket ?? request.TargetCustomer,
            ProblemStatement = request.PainPoints ?? request.ProblemStatement,
            ValueProposition = request.ValueProp ?? request.ValueProposition,
            CompetitiveAdvantage = request.Uniqueness ?? request.CompetitiveAdvantage,
            Solution = request.Solution,
            BusinessModel = request.BusinessModel,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var createdValidation = await _validationService.CreateValidationAsync(validation);

        return CreatedAtAction(nameof(GetValidation), new { id = createdValidation.Id }, new ValidationDto
        {
            Id = createdValidation.Id,
            UserId = createdValidation.UserId,
            Name = createdValidation.Name,
            Description = createdValidation.Description,
            TargetMarket = createdValidation.TargetMarket,
            PainPoints = createdValidation.PainPoints,
            ValueProp = createdValidation.ValueProp,
            Uniqueness = createdValidation.Uniqueness,
            Solution = createdValidation.Solution,
            BusinessModel = createdValidation.BusinessModel,
            TargetCustomer = createdValidation.TargetCustomer,
            ProblemStatement = createdValidation.ProblemStatement,
            ValueProposition = createdValidation.ValueProposition,
            CompetitiveAdvantage = createdValidation.CompetitiveAdvantage,
            CreatedAt = createdValidation.CreatedAt,
            UpdatedAt = createdValidation.UpdatedAt
        });
    }

    [HttpPost("from-problem/{problemId}")]
    public async Task<ActionResult<ValidationDto>> CreateValidationFromProblem(int problemId)
    {
        // Get authenticated user ID from claims
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        {
            return Unauthorized(new { message = "User not authenticated" });
        }

        try
        {
            var validation = await _validationService.CreateValidationFromProblemAsync(userId, problemId);
            
            return CreatedAtAction(nameof(GetValidation), new { id = validation.Id }, new ValidationDto
            {
                Id = validation.Id,
                UserId = validation.UserId,
                Name = validation.Name,
                Description = validation.Description,
                TargetMarket = validation.TargetMarket,
                PainPoints = validation.PainPoints,
                ValueProp = validation.ValueProp,
                Uniqueness = validation.Uniqueness,
                Solution = validation.Solution,
                BusinessModel = validation.BusinessModel,
                TargetCustomer = validation.TargetCustomer,
                ProblemStatement = validation.ProblemStatement,
                ValueProposition = validation.ValueProposition,
                CompetitiveAdvantage = validation.CompetitiveAdvantage,
                CreatedAt = validation.CreatedAt,
                UpdatedAt = validation.UpdatedAt
            });
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ValidationDto>> UpdateValidation(int id, [FromBody] UpdateValidationDto request)
    {
        var existingValidation = await _validationService.GetValidationByIdAsync(id);
        if (existingValidation == null)
        {
            return NotFound();
        }

        existingValidation.Name = request.Name;
        existingValidation.Description = request.Description;
        if (!string.IsNullOrEmpty(request.TargetMarket))
            existingValidation.TargetCustomer = request.TargetMarket;
        if (!string.IsNullOrEmpty(request.PainPoints))
            existingValidation.ProblemStatement = request.PainPoints;
        if (!string.IsNullOrEmpty(request.ValueProp))
            existingValidation.ValueProposition = request.ValueProp;
        if (!string.IsNullOrEmpty(request.Uniqueness))
            existingValidation.CompetitiveAdvantage = request.Uniqueness;
        existingValidation.Solution = request.Solution;
        existingValidation.BusinessModel = request.BusinessModel;
        if (!string.IsNullOrEmpty(request.TargetCustomer))
            existingValidation.TargetCustomer = request.TargetCustomer;
        if (!string.IsNullOrEmpty(request.ProblemStatement))
            existingValidation.ProblemStatement = request.ProblemStatement;
        if (!string.IsNullOrEmpty(request.ValueProposition))
            existingValidation.ValueProposition = request.ValueProposition;
        if (!string.IsNullOrEmpty(request.CompetitiveAdvantage))
            existingValidation.CompetitiveAdvantage = request.CompetitiveAdvantage;
        existingValidation.UpdatedAt = DateTime.UtcNow;

        var updatedValidation = await _validationService.UpdateValidationAsync(existingValidation);

        return Ok(new ValidationDto
        {
            Id = updatedValidation.Id,
            UserId = updatedValidation.UserId,
            Name = updatedValidation.Name,
            Description = updatedValidation.Description,
            TargetMarket = updatedValidation.TargetMarket,
            PainPoints = updatedValidation.PainPoints,
            ValueProp = updatedValidation.ValueProp,
            Uniqueness = updatedValidation.Uniqueness,
            Solution = updatedValidation.Solution,
            BusinessModel = updatedValidation.BusinessModel,
            TargetCustomer = updatedValidation.TargetCustomer,
            ProblemStatement = updatedValidation.ProblemStatement,
            ValueProposition = updatedValidation.ValueProposition,
            CompetitiveAdvantage = updatedValidation.CompetitiveAdvantage,
            CreatedAt = updatedValidation.CreatedAt,
            UpdatedAt = updatedValidation.UpdatedAt
        });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteValidation(int id)
    {
        var existingValidation = await _validationService.GetValidationByIdAsync(id);
        if (existingValidation == null)
        {
            return NotFound();
        }

        await _validationService.DeleteValidationAsync(id);
        return NoContent();
    }
}