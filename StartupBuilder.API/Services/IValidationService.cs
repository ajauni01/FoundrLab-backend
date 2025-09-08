using StartupBuilder.API.Models;

namespace StartupBuilder.API.Services;

public interface IValidationService
{
    Task<IEnumerable<Validation>> GetValidationsByUserIdAsync(int userId);
    Task<Validation?> GetValidationByIdAsync(int id);
    Task<Validation> CreateValidationAsync(Validation validation);
    Task<Validation> UpdateValidationAsync(Validation validation);
    Task DeleteValidationAsync(int id);
    Task<Validation> CreateValidationFromProblemAsync(int userId, int problemId);
}