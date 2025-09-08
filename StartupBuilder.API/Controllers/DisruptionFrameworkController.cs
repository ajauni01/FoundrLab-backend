using Microsoft.AspNetCore.Mvc;
using StartupBuilder.API.Services;

namespace StartupBuilder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DisruptionFrameworkController : ControllerBase
{
    private readonly IDisruptionFrameworkService _disruptionService;

    public DisruptionFrameworkController(IDisruptionFrameworkService disruptionService)
    {
        _disruptionService = disruptionService;
    }

    [HttpGet("questions")]
    public ActionResult<List<DisruptionQuestionDto>> GetDisruptionQuestions()
    {
        try
        {
            var questions = _disruptionService.GetDisruptionQuestions();
            return Ok(questions);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error fetching disruption questions: {ex.Message}");
        }
    }

    [HttpPost("analyze")]
    public async Task<ActionResult<DisruptionAnalysisResult>> AnalyzeDisruptionPotential([FromBody] DisruptionAnalysisRequest request)
    {
        try
        {
            var analysis = await _disruptionService.AnalyzeDisruptionPotential(request.ChatHistory, request.ProblemStatement);
            return Ok(analysis);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error analyzing disruption potential: {ex.Message}");
        }
    }
}

public class DisruptionAnalysisRequest
{
    public string ChatHistory { get; set; } = string.Empty;
    public string ProblemStatement { get; set; } = string.Empty;
}