using Microsoft.AspNetCore.Mvc;
using StartupBuilder.API.Services;
using StartupBuilder.API.DTOs;

namespace StartupBuilder.API.Controllers;

[ApiController]
[Route("api/evangelists")]
public class EvangelistController : ControllerBase
{
    private readonly IEvangelistService _evangelistService;

    public EvangelistController(IEvangelistService evangelistService)
    {
        _evangelistService = evangelistService;
    }

    [HttpGet("validation/{validationId}")]
    public async Task<ActionResult<IEnumerable<EvangelistDto>>> GetEvangelistsByValidation(int validationId)
    {
        try
        {
            var evangelists = await _evangelistService.GetEvangelistsByValidationIdAsync(validationId);
            return Ok(evangelists);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error fetching evangelists: {ex.Message}");
        }
    }

    [HttpPost]
    public async Task<ActionResult<EvangelistDto>> CreateEvangelist([FromBody] CreateEvangelistDto createDto)
    {
        try
        {
            var evangelist = await _evangelistService.CreateEvangelistAsync(createDto);
            return CreatedAtAction(nameof(GetEvangelistByToken), new { token = evangelist.ShareToken }, evangelist);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error creating evangelist: {ex.Message}");
        }
    }

    [HttpGet("token/{token}")]
    public async Task<ActionResult<EvangelistDto>> GetEvangelistByToken(string token)
    {
        try
        {
            var evangelist = await _evangelistService.GetEvangelistByTokenAsync(token);
            if (evangelist == null)
                return NotFound("Evangelist not found");

            return Ok(evangelist);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error fetching evangelist: {ex.Message}");
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<EvangelistDto>> UpdateEvangelist(int id, [FromBody] EvangelistDto evangelistDto)
    {
        try
        {
            var updatedEvangelist = await _evangelistService.UpdateEvangelistAsync(id, evangelistDto);
            return Ok(updatedEvangelist);
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error updating evangelist: {ex.Message}");
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteEvangelist(int id)
    {
        try
        {
            var result = await _evangelistService.DeleteEvangelistAsync(id);
            if (!result)
                return NotFound("Evangelist not found");

            return NoContent();
        }
        catch (Exception ex)
        {
            return BadRequest($"Error deleting evangelist: {ex.Message}");
        }
    }

    [HttpPost("chat/start/{token}")]
    public async Task<ActionResult<ChatSessionDto>> StartChatSession(string token)
    {
        try
        {
            var session = await _evangelistService.StartChatSessionAsync(token);
            return Ok(session);
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error starting chat session: {ex.Message}");
        }
    }

    [HttpGet("chat/{sessionId}")]
    public async Task<ActionResult<ChatSessionDto>> GetChatSession(string sessionId)
    {
        try
        {
            var session = await _evangelistService.GetChatSessionAsync(sessionId);
            return Ok(session);
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error fetching chat session: {ex.Message}");
        }
    }

    [HttpPut("chat/{sessionId}")]
    public async Task<ActionResult<ChatSessionDto>> UpdateChatSession(string sessionId, [FromBody] List<ChatMessage> messages)
    {
        try
        {
            var session = await _evangelistService.UpdateChatSessionAsync(sessionId, messages);
            return Ok(session);
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error updating chat session: {ex.Message}");
        }
    }

    [HttpPost("chat/{sessionId}/complete")]
    public async Task<ActionResult<EvangelistInteractionDto>> CompleteChatSession(string sessionId)
    {
        try
        {
            var interaction = await _evangelistService.CompleteChatSessionAsync(sessionId);
            return Ok(interaction);
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error completing chat session: {ex.Message}");
        }
    }

    [HttpPost("report/{validationId}/generate")]
    public async Task<ActionResult<EvangelistReportDto>> GenerateReport(int validationId)
    {
        try
        {
            var report = await _evangelistService.GenerateReportAsync(validationId);
            return Ok(report);
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error generating report: {ex.Message}");
        }
    }

    [HttpGet("report/{validationId}")]
    public async Task<ActionResult<EvangelistReportDto>> GetReport(int validationId)
    {
        try
        {
            var report = await _evangelistService.GetReportAsync(validationId);
            if (report == null)
                return NotFound("Report not found");

            return Ok(report);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error fetching report: {ex.Message}");
        }
    }

    [HttpGet("report/{validationId}/download")]
    public async Task<ActionResult> DownloadReport(int validationId)
    {
        try
        {
            var reportBytes = await _evangelistService.ExportReportAsDocxAsync(validationId);
            var fileName = $"evangelist-report-{validationId}-{DateTime.UtcNow:yyyyMMdd}.docx";
            
            return File(reportBytes, "application/vnd.openxmlformats-officedocument.wordprocessingml.document", fileName);
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error downloading report: {ex.Message}");
        }
    }
}