using StartupBuilder.API.DTOs;
using StartupBuilder.API.Models;

namespace StartupBuilder.API.Services;

public interface IEvangelistService
{
    Task<IEnumerable<EvangelistDto>> GetEvangelistsByValidationIdAsync(int validationId);
    Task<EvangelistDto> CreateEvangelistAsync(CreateEvangelistDto createDto);
    Task<EvangelistDto?> GetEvangelistByTokenAsync(string token);
    Task<EvangelistDto> UpdateEvangelistAsync(int id, EvangelistDto evangelistDto);
    Task<bool> DeleteEvangelistAsync(int id);
    
    // Interaction management
    Task<ChatSessionDto> StartChatSessionAsync(string token);
    Task<ChatSessionDto> GetChatSessionAsync(string sessionId);
    Task<ChatSessionDto> UpdateChatSessionAsync(string sessionId, List<ChatMessage> messages);
    Task<EvangelistInteractionDto> CompleteChatSessionAsync(string sessionId);
    
    // Report generation
    Task<EvangelistReportDto> GenerateReportAsync(int validationId);
    Task<EvangelistReportDto?> GetReportAsync(int validationId);
    Task<byte[]> ExportReportAsDocxAsync(int validationId);
}