using StartupBuilder.API.DTOs;
using StartupBuilder.API.Models;

namespace StartupBuilder.API.Services
{
    public interface IUserManagementService
    {
        // SuperAdmin Functions
        Task<List<UserSummaryDto>> GetAllUsersAsync();
        Task<List<ProfessorDto>> GetAllProfessorsAsync();
        Task<List<StudentDto>> GetAllStudentsAsync();
        Task<UserSummaryDto?> CreateProfessorAsync(CreateProfessorRequest request, int createdByUserId);
        Task<bool> DeleteUserAsync(int userId, int deletedByUserId);
        Task<List<CourseDto>> GetAllCoursesAsync();
        Task<List<BatchDto>> GetAllBatchesAsync();
        Task<CourseDto?> CreateCourseAsync(CreateCourseRequest request, int createdByUserId);
        Task<BatchDto?> CreateBatchAsync(CreateBatchRequest request, int createdByUserId);
        Task<object> GetSystemStatisticsAsync();

        // Professor Functions
        Task<List<StudentDto>> GetStudentsInProfessorBatchesAsync(int professorId);
        Task<List<BatchDto>> GetProfessorBatchesAsync(int professorId);
        Task<StudentDto?> CreateStudentAsync(CreateStudentRequest request, int createdByUserId);
        Task<GradeDto?> CreateGradeAsync(CreateGradeRequest request, int gradedByUserId);
        Task<bool> UpdateStudentProbationAsync(UpdateProbationRequest request, int updatedByUserId);
        Task<List<GradeDto>> GetStudentGradesAsync(int studentId, int professorId);
        Task<object> GetProfessorAnalyticsAsync(int professorId);

        // Student Functions
        Task<StudentDto?> GetStudentProfileAsync(int studentId);
        Task<List<EnrollmentDto>> GetStudentEnrollmentsAsync(int studentId);
        Task<List<GradeDto>> GetStudentGradesAsync(int studentId);
        Task<List<Announcement>> GetStudentAnnouncementsAsync(int studentId);

        // General Functions
        Task<bool> CanAccessUserAsync(int requestingUserId, int targetUserId);
        Task<bool> CanManageStudentAsync(int professorId, int studentId);
        Task<ApplicationUser?> GetUserByIdAsync(int userId);
    }
}