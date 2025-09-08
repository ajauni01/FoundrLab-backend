using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StartupBuilder.API.DTOs;
using StartupBuilder.API.Models;
using StartupBuilder.API.Services;
using System.Security.Claims;

namespace StartupBuilder.API.Controllers
{
    [ApiController]
    [Route("api/user-management")]
    [Authorize]
    public class UserManagementController : ControllerBase
    {
        private readonly IUserManagementService _userManagementService;
        private readonly ILogger<UserManagementController> _logger;

        public UserManagementController(
            IUserManagementService userManagementService,
            ILogger<UserManagementController> logger)
        {
            _userManagementService = userManagementService;
            _logger = logger;
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out int userId) ? userId : 0;
        }

        private bool IsInRole(string role)
        {
            return User.IsInRole(role);
        }

        #region SuperAdmin Endpoints

        [HttpGet("users")]
        [Authorize(Roles = "0")]
        public async Task<ActionResult<List<UserSummaryDto>>> GetAllUsers()
        {
            var users = await _userManagementService.GetAllUsersAsync();
            return Ok(users);
        }

        [HttpGet("professors")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult<List<ProfessorDto>>> GetAllProfessors()
        {
            var professors = await _userManagementService.GetAllProfessorsAsync();
            return Ok(professors);
        }

        [HttpGet("students")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult<List<StudentDto>>> GetAllStudents()
        {
            var students = await _userManagementService.GetAllStudentsAsync();
            return Ok(students);
        }

        [HttpPost("professors")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult<UserSummaryDto>> CreateProfessor([FromBody] CreateProfessorRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _userManagementService.CreateProfessorAsync(request, GetCurrentUserId());
            if (result == null)
                return BadRequest(new { message = "Email already exists or creation failed." });

            return CreatedAtAction(nameof(GetAllProfessors), new { id = result.Id }, result);
        }

        [HttpDelete("users/{userId}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult> DeleteUser(int userId)
        {
            var success = await _userManagementService.DeleteUserAsync(userId, GetCurrentUserId());
            if (!success)
                return BadRequest(new { message = "User deletion failed." });

            return Ok(new { message = "User deleted successfully." });
        }

        [HttpGet("courses")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult<List<CourseDto>>> GetAllCourses()
        {
            var courses = await _userManagementService.GetAllCoursesAsync();
            return Ok(courses);
        }

        [HttpGet("batches")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult<List<BatchDto>>> GetAllBatches()
        {
            var batches = await _userManagementService.GetAllBatchesAsync();
            return Ok(batches);
        }

        [HttpPost("courses")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult<CourseDto>> CreateCourse([FromBody] CreateCourseRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _userManagementService.CreateCourseAsync(request, GetCurrentUserId());
            if (result == null)
                return BadRequest(new { message = "Course creation failed." });

            return CreatedAtAction(nameof(GetAllCourses), new { id = result.Id }, result);
        }

        [HttpPost("batches")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult<BatchDto>> CreateBatch([FromBody] CreateBatchRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _userManagementService.CreateBatchAsync(request, GetCurrentUserId());
            if (result == null)
                return BadRequest(new { message = "Batch creation failed." });

            return CreatedAtAction(nameof(GetAllBatches), new { id = result.Id }, result);
        }

        [HttpGet("statistics")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult> GetSystemStatistics()
        {
            var stats = await _userManagementService.GetSystemStatisticsAsync();
            return Ok(stats);
        }

        #endregion

        #region Professor Endpoints

        [HttpGet("professor/students")]
        [Authorize(Roles = "Professor")]
        public async Task<ActionResult<List<StudentDto>>> GetProfessorStudents()
        {
            var students = await _userManagementService.GetStudentsInProfessorBatchesAsync(GetCurrentUserId());
            return Ok(students);
        }

        [HttpGet("professor/batches")]
        [Authorize(Roles = "Professor")]
        public async Task<ActionResult<List<BatchDto>>> GetProfessorBatches()
        {
            var batches = await _userManagementService.GetProfessorBatchesAsync(GetCurrentUserId());
            return Ok(batches);
        }

        [HttpPost("professor/students")]
        [Authorize(Roles = "Professor")]
        public async Task<ActionResult<StudentDto>> CreateStudent([FromBody] CreateStudentRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _userManagementService.CreateStudentAsync(request, GetCurrentUserId());
            if (result == null)
                return BadRequest(new { message = "Email already exists, invalid batch, or creation failed." });

            return CreatedAtAction(nameof(GetProfessorStudents), new { id = result.Id }, result);
        }

        [HttpPost("professor/grades")]
        [Authorize(Roles = "Professor")]
        public async Task<ActionResult<GradeDto>> CreateGrade([FromBody] CreateGradeRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _userManagementService.CreateGradeAsync(request, GetCurrentUserId());
            if (result == null)
                return BadRequest(new { message = "Grade creation failed or unauthorized." });

            return CreatedAtAction(nameof(GetStudentGrades), new { studentId = result.StudentId }, result);
        }

        [HttpPut("professor/students/probation")]
        [Authorize(Roles = "Professor")]
        public async Task<ActionResult> UpdateStudentProbation([FromBody] UpdateProbationRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var success = await _userManagementService.UpdateStudentProbationAsync(request, GetCurrentUserId());
            if (!success)
                return BadRequest(new { message = "Probation update failed or unauthorized." });

            return Ok(new { message = "Student probation status updated successfully." });
        }

        [HttpGet("professor/students/{studentId}/grades")]
        [Authorize(Roles = "Professor")]
        public async Task<ActionResult<List<GradeDto>>> GetStudentGrades(int studentId)
        {
            var grades = await _userManagementService.GetStudentGradesAsync(studentId, GetCurrentUserId());
            return Ok(grades);
        }

        [HttpGet("professor/analytics")]
        [Authorize(Roles = "Professor")]
        public async Task<ActionResult> GetProfessorAnalytics()
        {
            var analytics = await _userManagementService.GetProfessorAnalyticsAsync(GetCurrentUserId());
            return Ok(analytics);
        }

        #endregion

        #region Student Endpoints

        [HttpGet("student/profile")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<StudentDto>> GetStudentProfile()
        {
            var profile = await _userManagementService.GetStudentProfileAsync(GetCurrentUserId());
            if (profile == null)
                return NotFound(new { message = "Student profile not found." });

            return Ok(profile);
        }

        [HttpGet("student/enrollments")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<List<EnrollmentDto>>> GetStudentEnrollments()
        {
            var enrollments = await _userManagementService.GetStudentEnrollmentsAsync(GetCurrentUserId());
            return Ok(enrollments);
        }

        [HttpGet("student/grades")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<List<GradeDto>>> GetStudentGrades()
        {
            var grades = await _userManagementService.GetStudentGradesAsync(GetCurrentUserId());
            return Ok(grades);
        }

        [HttpGet("student/announcements")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<List<Announcement>>> GetStudentAnnouncements()
        {
            var announcements = await _userManagementService.GetStudentAnnouncementsAsync(GetCurrentUserId());
            return Ok(announcements);
        }

        #endregion

        #region Shared Endpoints

        [HttpGet("user/{userId}")]
        public async Task<ActionResult<ApplicationUser>> GetUser(int userId)
        {
            var currentUserId = GetCurrentUserId();
            var canAccess = await _userManagementService.CanAccessUserAsync(currentUserId, userId);
            
            if (!canAccess)
                return Forbid();

            var user = await _userManagementService.GetUserByIdAsync(userId);
            if (user == null)
                return NotFound(new { message = "User not found." });

            return Ok(user);
        }

        #endregion
    }
}