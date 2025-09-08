using System;

namespace StartupBuilder.API.DTOs
{
    public class ConceptDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Domain { get; set; }
        public string? ProblemStatement { get; set; }
        public int? ProblemId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class CreateConceptFromProblemRequest
    {
        public int ProblemId { get; set; }
        public string? AdditionalNotes { get; set; }
    }

    public class CreateConceptRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Domain { get; set; }
        public string? ProblemStatement { get; set; }
    }

    public class MoveConceptToValidationRequest
    {
        public int ConceptId { get; set; }
        public bool IncludeEvangelists { get; set; } = true;
    }
}