using Microsoft.EntityFrameworkCore;
using StartupBuilder.API.Data;
using StartupBuilder.API.DTOs;
using StartupBuilder.API.Models;

namespace StartupBuilder.API.Services
{
    public class UserManagementService : IUserManagementService
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuthService _authService;
        private readonly ILogger<UserManagementService> _logger;

        public UserManagementService(
            ApplicationDbContext context,
            IAuthService authService,
            ILogger<UserManagementService> logger)
        {
            _context = context;
            _authService = authService;
            _logger = logger;
        }

        #region SuperAdmin Functions

        public async Task<List<UserSummaryDto>> GetAllUsersAsync()
        {
            var users = await _context.Users
                .Where(u => u.IsActive)
                .OrderBy(u => u.Role)
                .ThenBy(u => u.LastName)
                .Select(u => new UserSummaryDto
                {
                    Id = u.Id,
                    Email = u.Email,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Role = u.Role,
                    RoleName = u.Role.ToString(),
                    PasswordSet = u.PasswordSet,
                    CreatedAt = u.CreatedAt,
                    LastLoginAt = u.LastLoginAt,
                    IsActive = u.IsActive
                })
                .ToListAsync();

            return users;
        }

        public async Task<List<ProfessorDto>> GetAllProfessorsAsync()
        {
            var professors = await _context.Users
                .Where(u => u.Role == UserRole.Professor && u.IsActive)
                .Include(u => u.CoursesCreated)
                .Include(u => u.BatchesCreated)
                    .ThenInclude(b => b.Enrollments)
                .Select(u => new ProfessorDto
                {
                    Id = u.Id,
                    Email = u.Email,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Role = u.Role,
                    RoleName = u.Role.ToString(),
                    PasswordSet = u.PasswordSet,
                    CreatedAt = u.CreatedAt,
                    LastLoginAt = u.LastLoginAt,
                    IsActive = u.IsActive,
                    TotalStudents = u.BatchesCreated.SelectMany(b => b.Enrollments).Count()
                })
                .ToListAsync();

            return professors;
        }

        public async Task<List<StudentDto>> GetAllStudentsAsync()
        {
            var students = await _context.Users
                .Where(u => u.Role == UserRole.Student && u.IsActive)
                .Include(u => u.Enrollments)
                    .ThenInclude(e => e.Batch)
                        .ThenInclude(b => b.Course)
                .Include(u => u.Enrollments)
                    .ThenInclude(e => e.Batch)
                        .ThenInclude(b => b.Professor)
                .Include(u => u.Grades)
                .Select(u => new StudentDto
                {
                    Id = u.Id,
                    Email = u.Email,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Role = u.Role,
                    RoleName = u.Role.ToString(),
                    PasswordSet = u.PasswordSet,
                    CreatedAt = u.CreatedAt,
                    LastLoginAt = u.LastLoginAt,
                    IsActive = u.IsActive,
                    IsOnProbation = u.Enrollments.Any(e => e.IsOnProbation),
                    AverageGrade = u.Grades.Any() ? u.Grades.Average(g => (g.Score / g.MaxScore) * 100) : 0
                })
                .ToListAsync();

            return students;
        }

        public async Task<UserSummaryDto?> CreateProfessorAsync(CreateProfessorRequest request, int createdByUserId)
        {
            try
            {
                // Check if email already exists
                var existingUser = await _authService.GetUserByEmailAsync(request.Email);
                if (existingUser != null)
                {
                    return null; // Email already exists
                }

                var professor = new ApplicationUser
                {
                    Email = request.Email,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Role = UserRole.Professor,
                    PasswordSet = false,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Users.Add(professor);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Professor created: {Email} by user {CreatedBy}", request.Email, createdByUserId);

                return new UserSummaryDto
                {
                    Id = professor.Id,
                    Email = professor.Email,
                    FirstName = professor.FirstName,
                    LastName = professor.LastName,
                    Role = professor.Role,
                    RoleName = professor.Role.ToString(),
                    PasswordSet = professor.PasswordSet,
                    CreatedAt = professor.CreatedAt,
                    LastLoginAt = professor.LastLoginAt,
                    IsActive = professor.IsActive
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating professor: {Email}", request.Email);
                return null;
            }
        }

        public async Task<bool> DeleteUserAsync(int userId, int deletedByUserId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return false;

                // Don't allow deleting SuperAdmin
                if (user.Role == UserRole.SuperAdmin) return false;

                user.IsActive = false;
                await _context.SaveChangesAsync();

                _logger.LogInformation("User deleted: {UserId} by user {DeletedBy}", userId, deletedByUserId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user: {UserId}", userId);
                return false;
            }
        }

        public async Task<List<CourseDto>> GetAllCoursesAsync()
        {
            return await _context.Courses
                .Include(c => c.CreatedBy)
                .Include(c => c.Batches)
                .Where(c => c.IsActive)
                .Select(c => new CourseDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    CreatedByUserId = c.CreatedByUserId,
                    CreatedByName = $"{c.CreatedBy.FirstName} {c.CreatedBy.LastName}",
                    CreatedAt = c.CreatedAt,
                    IsActive = c.IsActive,
                    BatchCount = c.Batches.Count(b => b.IsActive)
                })
                .ToListAsync();
        }

        public async Task<List<BatchDto>> GetAllBatchesAsync()
        {
            return await _context.Batches
                .Include(b => b.Course)
                .Include(b => b.Professor)
                .Include(b => b.Enrollments)
                .Where(b => b.IsActive)
                .Select(b => new BatchDto
                {
                    Id = b.Id,
                    Name = b.Name,
                    CourseId = b.CourseId,
                    CourseName = b.Course.Name,
                    ProfessorId = b.ProfessorId,
                    ProfessorName = $"{b.Professor.FirstName} {b.Professor.LastName}",
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    MaxStudents = b.MaxStudents,
                    EnrolledStudents = b.Enrollments.Count(e => e.IsActive),
                    CreatedAt = b.CreatedAt,
                    IsActive = b.IsActive
                })
                .ToListAsync();
        }

        public async Task<CourseDto?> CreateCourseAsync(CreateCourseRequest request, int createdByUserId)
        {
            try
            {
                var course = new Course
                {
                    Name = request.Name,
                    Description = request.Description,
                    CreatedByUserId = createdByUserId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Courses.Add(course);
                await _context.SaveChangesAsync();

                // Reload with navigation properties
                var courseWithNav = await _context.Courses
                    .Include(c => c.CreatedBy)
                    .Include(c => c.Batches)
                    .FirstAsync(c => c.Id == course.Id);

                return new CourseDto
                {
                    Id = courseWithNav.Id,
                    Name = courseWithNav.Name,
                    Description = courseWithNav.Description,
                    CreatedByUserId = courseWithNav.CreatedByUserId,
                    CreatedByName = $"{courseWithNav.CreatedBy.FirstName} {courseWithNav.CreatedBy.LastName}",
                    CreatedAt = courseWithNav.CreatedAt,
                    IsActive = courseWithNav.IsActive,
                    BatchCount = 0
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating course: {CourseName}", request.Name);
                return null;
            }
        }

        public async Task<BatchDto?> CreateBatchAsync(CreateBatchRequest request, int createdByUserId)
        {
            try
            {
                var batch = new Batch
                {
                    Name = request.Name,
                    CourseId = request.CourseId,
                    ProfessorId = request.ProfessorId,
                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    MaxStudents = request.MaxStudents,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Batches.Add(batch);
                await _context.SaveChangesAsync();

                // Reload with navigation properties
                var batchWithNav = await _context.Batches
                    .Include(b => b.Course)
                    .Include(b => b.Professor)
                    .Include(b => b.Enrollments)
                    .FirstAsync(b => b.Id == batch.Id);

                return new BatchDto
                {
                    Id = batchWithNav.Id,
                    Name = batchWithNav.Name,
                    CourseId = batchWithNav.CourseId,
                    CourseName = batchWithNav.Course.Name,
                    ProfessorId = batchWithNav.ProfessorId,
                    ProfessorName = $"{batchWithNav.Professor.FirstName} {batchWithNav.Professor.LastName}",
                    StartDate = batchWithNav.StartDate,
                    EndDate = batchWithNav.EndDate,
                    MaxStudents = batchWithNav.MaxStudents,
                    EnrolledStudents = 0,
                    CreatedAt = batchWithNav.CreatedAt,
                    IsActive = batchWithNav.IsActive
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating batch: {BatchName}", request.Name);
                return null;
            }
        }

        public async Task<object> GetSystemStatisticsAsync()
        {
            var stats = new
            {
                TotalUsers = await _context.Users.CountAsync(u => u.IsActive),
                TotalProfessors = await _context.Users.CountAsync(u => u.Role == UserRole.Professor && u.IsActive),
                TotalStudents = await _context.Users.CountAsync(u => u.Role == UserRole.Student && u.IsActive),
                TotalCourses = await _context.Courses.CountAsync(c => c.IsActive),
                TotalBatches = await _context.Batches.CountAsync(b => b.IsActive),
                ActiveEnrollments = await _context.StudentEnrollments.CountAsync(e => e.IsActive),
                StudentsOnProbation = await _context.StudentEnrollments.CountAsync(e => e.IsOnProbation && e.IsActive),
                RecentActivity = new
                {
                    NewUsersThisWeek = await _context.Users
                        .CountAsync(u => u.CreatedAt >= DateTime.UtcNow.AddDays(-7) && u.IsActive),
                    NewEnrollmentsThisWeek = await _context.StudentEnrollments
                        .CountAsync(e => e.EnrolledAt >= DateTime.UtcNow.AddDays(-7) && e.IsActive),
                    GradesThisWeek = await _context.Grades
                        .CountAsync(g => g.GradedAt >= DateTime.UtcNow.AddDays(-7))
                }
            };

            return stats;
        }

        #endregion

        #region Professor Functions

        public async Task<List<StudentDto>> GetStudentsInProfessorBatchesAsync(int professorId)
        {
            var students = await _context.StudentEnrollments
                .Include(e => e.Student)
                .Include(e => e.Batch)
                    .ThenInclude(b => b.Course)
                .Include(e => e.Student.Grades)
                .Where(e => e.Batch.ProfessorId == professorId && e.IsActive)
                .Select(e => new StudentDto
                {
                    Id = e.Student.Id,
                    Email = e.Student.Email,
                    FirstName = e.Student.FirstName,
                    LastName = e.Student.LastName,
                    Role = e.Student.Role,
                    RoleName = e.Student.Role.ToString(),
                    PasswordSet = e.Student.PasswordSet,
                    CreatedAt = e.Student.CreatedAt,
                    LastLoginAt = e.Student.LastLoginAt,
                    IsActive = e.Student.IsActive,
                    IsOnProbation = e.IsOnProbation,
                    ProbationReason = e.ProbationReason,
                    AverageGrade = e.Student.Grades.Any() ? 
                        e.Student.Grades.Average(g => (g.Score / g.MaxScore) * 100) : 0
                })
                .ToListAsync();

            return students;
        }

        public async Task<List<BatchDto>> GetProfessorBatchesAsync(int professorId)
        {
            return await _context.Batches
                .Include(b => b.Course)
                .Include(b => b.Professor)
                .Include(b => b.Enrollments)
                .Where(b => b.ProfessorId == professorId && b.IsActive)
                .Select(b => new BatchDto
                {
                    Id = b.Id,
                    Name = b.Name,
                    CourseId = b.CourseId,
                    CourseName = b.Course.Name,
                    ProfessorId = b.ProfessorId,
                    ProfessorName = $"{b.Professor.FirstName} {b.Professor.LastName}",
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    MaxStudents = b.MaxStudents,
                    EnrolledStudents = b.Enrollments.Count(e => e.IsActive),
                    CreatedAt = b.CreatedAt,
                    IsActive = b.IsActive
                })
                .ToListAsync();
        }

        public async Task<StudentDto?> CreateStudentAsync(CreateStudentRequest request, int createdByUserId)
        {
            try
            {
                // Check if email already exists
                var existingUser = await _authService.GetUserByEmailAsync(request.Email);
                if (existingUser != null)
                {
                    return null; // Email already exists
                }

                // Verify the professor can create students in this batch
                var batch = await _context.Batches.FindAsync(request.BatchId);
                if (batch == null || batch.ProfessorId != createdByUserId)
                {
                    return null; // Invalid batch or unauthorized
                }

                var student = new ApplicationUser
                {
                    Email = request.Email,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Role = UserRole.Student,
                    PasswordSet = false,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Users.Add(student);
                await _context.SaveChangesAsync();

                // Create enrollment
                var enrollment = new StudentEnrollment
                {
                    StudentId = student.Id,
                    BatchId = request.BatchId,
                    IsActive = true,
                    EnrolledAt = DateTime.UtcNow
                };

                _context.StudentEnrollments.Add(enrollment);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Student created: {Email} by professor {ProfessorId}", request.Email, createdByUserId);

                return new StudentDto
                {
                    Id = student.Id,
                    Email = student.Email,
                    FirstName = student.FirstName,
                    LastName = student.LastName,
                    Role = student.Role,
                    RoleName = student.Role.ToString(),
                    PasswordSet = student.PasswordSet,
                    CreatedAt = student.CreatedAt,
                    LastLoginAt = student.LastLoginAt,
                    IsActive = student.IsActive,
                    IsOnProbation = false,
                    AverageGrade = 0
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating student: {Email}", request.Email);
                return null;
            }
        }

        public async Task<GradeDto?> CreateGradeAsync(CreateGradeRequest request, int gradedByUserId)
        {
            try
            {
                // Verify the professor can grade this student
                var canManage = await CanManageStudentAsync(gradedByUserId, request.StudentId);
                if (!canManage) return null;

                var grade = new Grade
                {
                    StudentId = request.StudentId,
                    EnrollmentId = request.EnrollmentId,
                    AssignmentName = request.AssignmentName,
                    Score = request.Score,
                    MaxScore = request.MaxScore,
                    Comments = request.Comments,
                    GradedByUserId = gradedByUserId,
                    GradedAt = DateTime.UtcNow
                };

                _context.Grades.Add(grade);
                await _context.SaveChangesAsync();

                // Reload with navigation properties
                var gradeWithNav = await _context.Grades
                    .Include(g => g.Student)
                    .Include(g => g.GradedBy)
                    .FirstAsync(g => g.Id == grade.Id);

                return new GradeDto
                {
                    Id = gradeWithNav.Id,
                    StudentId = gradeWithNav.StudentId,
                    StudentName = $"{gradeWithNav.Student.FirstName} {gradeWithNav.Student.LastName}",
                    AssignmentName = gradeWithNav.AssignmentName,
                    Score = gradeWithNav.Score,
                    MaxScore = gradeWithNav.MaxScore,
                    Comments = gradeWithNav.Comments,
                    GradedAt = gradeWithNav.GradedAt,
                    GradedByName = $"{gradeWithNav.GradedBy.FirstName} {gradeWithNav.GradedBy.LastName}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating grade for student: {StudentId}", request.StudentId);
                return null;
            }
        }

        public async Task<bool> UpdateStudentProbationAsync(UpdateProbationRequest request, int updatedByUserId)
        {
            try
            {
                // Verify the professor can manage this student
                var canManage = await CanManageStudentAsync(updatedByUserId, request.StudentId);
                if (!canManage) return false;

                var enrollment = await _context.StudentEnrollments
                    .FirstOrDefaultAsync(e => e.Id == request.EnrollmentId && e.StudentId == request.StudentId);

                if (enrollment == null) return false;

                enrollment.IsOnProbation = request.IsOnProbation;
                enrollment.ProbationReason = request.IsOnProbation ? request.ProbationReason : null;
                enrollment.ProbationDate = request.IsOnProbation ? DateTime.UtcNow : null;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Student probation updated: {StudentId} by professor {ProfessorId}", 
                    request.StudentId, updatedByUserId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating student probation: {StudentId}", request.StudentId);
                return false;
            }
        }

        public async Task<List<GradeDto>> GetStudentGradesAsync(int studentId, int professorId)
        {
            // Verify the professor can view this student's grades
            var canManage = await CanManageStudentAsync(professorId, studentId);
            if (!canManage) return new List<GradeDto>();

            return await _context.Grades
                .Include(g => g.Student)
                .Include(g => g.GradedBy)
                .Where(g => g.StudentId == studentId)
                .Select(g => new GradeDto
                {
                    Id = g.Id,
                    StudentId = g.StudentId,
                    StudentName = $"{g.Student.FirstName} {g.Student.LastName}",
                    AssignmentName = g.AssignmentName,
                    Score = g.Score,
                    MaxScore = g.MaxScore,
                    Comments = g.Comments,
                    GradedAt = g.GradedAt,
                    GradedByName = $"{g.GradedBy.FirstName} {g.GradedBy.LastName}"
                })
                .OrderByDescending(g => g.GradedAt)
                .ToListAsync();
        }

        public async Task<object> GetProfessorAnalyticsAsync(int professorId)
        {
            var batches = await _context.Batches
                .Include(b => b.Enrollments)
                    .ThenInclude(e => e.Student)
                        .ThenInclude(s => s.Grades)
                .Where(b => b.ProfessorId == professorId && b.IsActive)
                .ToListAsync();

            var analytics = new
            {
                TotalBatches = batches.Count,
                TotalStudents = batches.SelectMany(b => b.Enrollments).Count(e => e.IsActive),
                StudentsOnProbation = batches.SelectMany(b => b.Enrollments).Count(e => e.IsOnProbation && e.IsActive),
                AverageClassSize = batches.Any() ? batches.Average(b => b.Enrollments.Count(e => e.IsActive)) : 0,
                TotalGrades = batches.SelectMany(b => b.Enrollments)
                    .SelectMany(e => e.Student.Grades).Count(),
                AverageGrade = batches.SelectMany(b => b.Enrollments)
                    .SelectMany(e => e.Student.Grades)
                    .Any() ? batches.SelectMany(b => b.Enrollments)
                    .SelectMany(e => e.Student.Grades)
                    .Average(g => (g.Score / g.MaxScore) * 100) : 0,
                BatchDetails = batches.Select(b => new
                {
                    BatchId = b.Id,
                    BatchName = b.Name,
                    StudentCount = b.Enrollments.Count(e => e.IsActive),
                    AverageGrade = b.Enrollments.SelectMany(e => e.Student.Grades).Any() ?
                        b.Enrollments.SelectMany(e => e.Student.Grades).Average(g => (g.Score / g.MaxScore) * 100) : 0
                })
            };

            return analytics;
        }

        #endregion

        #region Student Functions

        public async Task<StudentDto?> GetStudentProfileAsync(int studentId)
        {
            var student = await _context.Users
                .Include(u => u.Enrollments)
                    .ThenInclude(e => e.Batch)
                        .ThenInclude(b => b.Course)
                .Include(u => u.Enrollments)
                    .ThenInclude(e => e.Batch)
                        .ThenInclude(b => b.Professor)
                .Include(u => u.Grades)
                .FirstOrDefaultAsync(u => u.Id == studentId && u.Role == UserRole.Student);

            if (student == null) return null;

            return new StudentDto
            {
                Id = student.Id,
                Email = student.Email,
                FirstName = student.FirstName,
                LastName = student.LastName,
                Role = student.Role,
                RoleName = student.Role.ToString(),
                PasswordSet = student.PasswordSet,
                CreatedAt = student.CreatedAt,
                LastLoginAt = student.LastLoginAt,
                IsActive = student.IsActive,
                IsOnProbation = student.Enrollments.Any(e => e.IsOnProbation),
                ProbationReason = student.Enrollments.FirstOrDefault(e => e.IsOnProbation)?.ProbationReason,
                AverageGrade = student.Grades.Any() ? student.Grades.Average(g => (g.Score / g.MaxScore) * 100) : 0,
                Enrollments = student.Enrollments.Select(e => new EnrollmentDto
                {
                    Id = e.Id,
                    StudentId = e.StudentId,
                    StudentName = $"{student.FirstName} {student.LastName}",
                    BatchId = e.BatchId,
                    BatchName = e.Batch.Name,
                    CourseName = e.Batch.Course.Name,
                    ProfessorName = $"{e.Batch.Professor.FirstName} {e.Batch.Professor.LastName}",
                    EnrolledAt = e.EnrolledAt,
                    IsOnProbation = e.IsOnProbation,
                    ProbationReason = e.ProbationReason,
                    ProbationDate = e.ProbationDate,
                    IsActive = e.IsActive
                }).ToList(),
                Grades = student.Grades.Select(g => new GradeDto
                {
                    Id = g.Id,
                    StudentId = g.StudentId,
                    StudentName = $"{student.FirstName} {student.LastName}",
                    AssignmentName = g.AssignmentName,
                    Score = g.Score,
                    MaxScore = g.MaxScore,
                    Comments = g.Comments,
                    GradedAt = g.GradedAt
                }).OrderByDescending(g => g.GradedAt).ToList()
            };
        }

        public async Task<List<EnrollmentDto>> GetStudentEnrollmentsAsync(int studentId)
        {
            return await _context.StudentEnrollments
                .Include(e => e.Batch)
                    .ThenInclude(b => b.Course)
                .Include(e => e.Batch)
                    .ThenInclude(b => b.Professor)
                .Include(e => e.Student)
                .Where(e => e.StudentId == studentId && e.IsActive)
                .Select(e => new EnrollmentDto
                {
                    Id = e.Id,
                    StudentId = e.StudentId,
                    StudentName = $"{e.Student.FirstName} {e.Student.LastName}",
                    BatchId = e.BatchId,
                    BatchName = e.Batch.Name,
                    CourseName = e.Batch.Course.Name,
                    ProfessorName = $"{e.Batch.Professor.FirstName} {e.Batch.Professor.LastName}",
                    EnrolledAt = e.EnrolledAt,
                    IsOnProbation = e.IsOnProbation,
                    ProbationReason = e.ProbationReason,
                    ProbationDate = e.ProbationDate,
                    IsActive = e.IsActive
                })
                .ToListAsync();
        }

        public async Task<List<GradeDto>> GetStudentGradesAsync(int studentId)
        {
            return await _context.Grades
                .Include(g => g.Student)
                .Include(g => g.GradedBy)
                .Where(g => g.StudentId == studentId)
                .Select(g => new GradeDto
                {
                    Id = g.Id,
                    StudentId = g.StudentId,
                    StudentName = $"{g.Student.FirstName} {g.Student.LastName}",
                    AssignmentName = g.AssignmentName,
                    Score = g.Score,
                    MaxScore = g.MaxScore,
                    Comments = g.Comments,
                    GradedAt = g.GradedAt,
                    GradedByName = $"{g.GradedBy.FirstName} {g.GradedBy.LastName}"
                })
                .OrderByDescending(g => g.GradedAt)
                .ToListAsync();
        }

        public async Task<List<Announcement>> GetStudentAnnouncementsAsync(int studentId)
        {
            var studentBatchIds = await _context.StudentEnrollments
                .Where(e => e.StudentId == studentId && e.IsActive)
                .Select(e => e.BatchId)
                .ToListAsync();

            return await _context.Announcements
                .Include(a => a.CreatedBy)
                .Where(a => a.IsActive && (a.IsGlobal || 
                    (a.BatchId.HasValue && studentBatchIds.Contains(a.BatchId.Value))))
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
        }

        #endregion

        #region General Functions

        public async Task<bool> CanAccessUserAsync(int requestingUserId, int targetUserId)
        {
            var requestingUser = await _context.Users.FindAsync(requestingUserId);
            if (requestingUser == null) return false;

            // SuperAdmin can access anyone
            if (requestingUser.Role == UserRole.SuperAdmin) return true;

            // Users can access their own data
            if (requestingUserId == targetUserId) return true;

            // Professors can access their students
            if (requestingUser.Role == UserRole.Professor)
            {
                return await CanManageStudentAsync(requestingUserId, targetUserId);
            }

            return false;
        }

        public async Task<bool> CanManageStudentAsync(int professorId, int studentId)
        {
            return await _context.StudentEnrollments
                .AnyAsync(e => e.StudentId == studentId && 
                              e.Batch.ProfessorId == professorId && 
                              e.IsActive);
        }

        public async Task<ApplicationUser?> GetUserByIdAsync(int userId)
        {
            return await _context.Users
                .Include(u => u.CoursesCreated)
                .Include(u => u.BatchesCreated)
                .Include(u => u.Enrollments)
                .Include(u => u.Grades)
                .FirstOrDefaultAsync(u => u.Id == userId);
        }

        #endregion
    }
}