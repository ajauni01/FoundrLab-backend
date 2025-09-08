using System.ComponentModel.DataAnnotations;
using StartupBuilder.API.Models;

namespace StartupBuilder.API.DTOs
{
    public class CreateProfessorRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        
        [Required]
        public string FirstName { get; set; } = string.Empty;
        
        [Required]
        public string LastName { get; set; } = string.Empty;
    }
    
    public class CreateStudentRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        
        [Required]
        public string FirstName { get; set; } = string.Empty;
        
        [Required]
        public string LastName { get; set; } = string.Empty;
        
        [Required]
        public int BatchId { get; set; }
    }
    
    public class UserSummaryDto
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string FullName => $"{FirstName} {LastName}";
        public UserRole Role { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public bool PasswordSet { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public bool IsActive { get; set; }
    }
    
    public class ProfessorDto : UserSummaryDto
    {
        public List<CourseDto> CoursesCreated { get; set; } = new();
        public List<BatchDto> BatchesCreated { get; set; } = new();
        public int TotalStudents { get; set; }
    }
    
    public class StudentDto : UserSummaryDto
    {
        public List<EnrollmentDto> Enrollments { get; set; } = new();
        public bool IsOnProbation { get; set; }
        public string? ProbationReason { get; set; }
        public List<GradeDto> Grades { get; set; } = new();
        public decimal AverageGrade { get; set; }
    }
    
    public class CourseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int CreatedByUserId { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
        public int BatchCount { get; set; }
    }
    
    public class BatchDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public int ProfessorId { get; set; }
        public string ProfessorName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int MaxStudents { get; set; }
        public int EnrolledStudents { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
    }
    
    public class EnrollmentDto
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public int BatchId { get; set; }
        public string BatchName { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public string ProfessorName { get; set; } = string.Empty;
        public DateTime EnrolledAt { get; set; }
        public bool IsOnProbation { get; set; }
        public string? ProbationReason { get; set; }
        public DateTime? ProbationDate { get; set; }
        public bool IsActive { get; set; }
    }
    
    public class GradeDto
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string AssignmentName { get; set; } = string.Empty;
        public decimal Score { get; set; }
        public decimal MaxScore { get; set; }
        public decimal Percentage => MaxScore > 0 ? (Score / MaxScore) * 100 : 0;
        public string? Comments { get; set; }
        public DateTime GradedAt { get; set; }
        public string GradedByName { get; set; } = string.Empty;
    }
    
    public class CreateCourseRequest
    {
        [Required]
        public string Name { get; set; } = string.Empty;
        
        public string Description { get; set; } = string.Empty;
    }
    
    public class CreateBatchRequest
    {
        [Required]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        public int CourseId { get; set; }
        
        [Required]
        public int ProfessorId { get; set; }
        
        public DateTime StartDate { get; set; } = DateTime.UtcNow;
        
        public DateTime? EndDate { get; set; }
        
        public int MaxStudents { get; set; } = 50;
    }
    
    public class CreateGradeRequest
    {
        [Required]
        public int StudentId { get; set; }
        
        [Required]
        public int EnrollmentId { get; set; }
        
        [Required]
        public string AssignmentName { get; set; } = string.Empty;
        
        [Required]
        [Range(0, double.MaxValue)]
        public decimal Score { get; set; }
        
        [Range(0.1, double.MaxValue)]
        public decimal MaxScore { get; set; } = 100;
        
        public string? Comments { get; set; }
    }
    
    public class UpdateProbationRequest
    {
        [Required]
        public int StudentId { get; set; }
        
        [Required]
        public int EnrollmentId { get; set; }
        
        [Required]
        public bool IsOnProbation { get; set; }
        
        public string? ProbationReason { get; set; }
    }
}