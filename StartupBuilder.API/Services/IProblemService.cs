using StartupBuilder.API.Models;
using StartupBuilder.API.DTOs;

namespace StartupBuilder.API.Services;

public interface IProblemService
{
    Task<IEnumerable<Problem>> GetProblemsByUserIdAsync(int userId);
    Task<Problem?> GetProblemByIdAsync(int id);
    Task<Problem> CreateProblemAsync(Problem problem);
    Task<Problem> UpdateProblemAsync(Problem problem);
    Task DeleteProblemAsync(int id);
    Task<IEnumerable<Problem>> GenerateProblemsAsync(int userId, GenerateProblemsDto request);
    Task<IEnumerable<Problem>> GenerateSimilarProblemsAsync(int userId, Problem baseProblem);
    Task<ProblemAnalysisDto> AnalyzeProblemAsync(AnalyzeProblemDto request);
}