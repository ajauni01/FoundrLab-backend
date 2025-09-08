using Microsoft.EntityFrameworkCore;
using StartupBuilder.API.Data;
using StartupBuilder.API.Models;

namespace StartupBuilder.API.Services;

public class ValidationService : IValidationService
{
    private readonly ApplicationDbContext _context;
    private readonly IProblemService _problemService;

    public ValidationService(ApplicationDbContext context, IProblemService problemService)
    {
        _context = context;
        _problemService = problemService;
    }

    public async Task<IEnumerable<Validation>> GetValidationsByUserIdAsync(int userId)
    {
        return await _context.Validations
            .Where(v => v.UserId == userId)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();
    }

    public async Task<Validation?> GetValidationByIdAsync(int id)
    {
        return await _context.Validations.FindAsync(id);
    }

    public async Task<Validation> CreateValidationAsync(Validation validation)
    {
        _context.Validations.Add(validation);
        await _context.SaveChangesAsync();
        return validation;
    }

    public async Task<Validation> UpdateValidationAsync(Validation validation)
    {
        _context.Validations.Update(validation);
        await _context.SaveChangesAsync();
        return validation;
    }

    public async Task DeleteValidationAsync(int id)
    {
        var validation = await _context.Validations.FindAsync(id);
        if (validation != null)
        {
            _context.Validations.Remove(validation);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<Validation> CreateValidationFromProblemAsync(int userId, int problemId)
    {
        var problem = await _problemService.GetProblemByIdAsync(problemId);
        if (problem == null || problem.UserId != userId)
        {
            throw new ArgumentException($"Problem with ID {problemId} not found or does not belong to user {userId}");
        }

        var validation = new Validation
        {
            UserId = userId,
            ProblemId = problemId,
            Name = problem.Title,
            Description = problem.Description,
            ProblemStatement = problem.Description,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Validations.Add(validation);
        
        // Remove the problem since it's now a concept
        _context.Problems.Remove(problem);
        
        await _context.SaveChangesAsync();
        
        return validation;
    }
}