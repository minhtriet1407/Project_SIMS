using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class StudentPortalService : IStudentPortalService
{
    private readonly IUnitOfWork _unitOfWork;

    public StudentPortalService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Student?> GetStudentEntityByUserIdAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return null;
        var students = await _unitOfWork.Repository<Student>().FindAsync(s => s.UserId == userId && !s.IsDeleted);
        return students.FirstOrDefault();
    }

    public async Task<MyProfileDto?> GetMyProfileAsync(string userId)
    {
        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return null;

        var department = await _unitOfWork.Repository<Department>().GetByIdAsync(student.DepartmentId);

        return new MyProfileDto
        {
            StudentId = student.StudentId,
            FullName = "Name is mapped in Controller",
            Email = "Email is mapped in Controller",
            DepartmentName = department?.Name ?? "N/A",
            DateOfBirth = student.DateOfBirth,
            Address = student.Address
        };
    }

    private async Task<Semester?> GetActiveSemesterAsync()
    {
        var semesters = await _unitOfWork.Repository<Semester>().FindAsync(s => s.IsActive && !s.IsDeleted);
        return semesters.OrderByDescending(s => s.StartDate).ThenBy(s => s.Id).FirstOrDefault();
    }

    private async Task<ILookup<Guid, Enrollment>> GetEnrollmentHistoryAsync(Guid studentId)
    {
        var history = await _unitOfWork.Repository<Enrollment>()
            .FindAsync(e => e.StudentId == studentId && !e.IsDeleted);
        return history.ToLookup(e => e.CourseId);
    }

    private static bool MeetsPrerequisite(Course course, ILookup<Guid, Enrollment> history) =>
        course.PrerequisiteCourseId is not Guid requiredId || history[requiredId].Any(e => e.Grade >= 5);

    public async Task<IEnumerable<AvailableCourseDto>> GetAvailableCoursesAsync(string userId)
    {
        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return Array.Empty<AvailableCourseDto>();
        var semester = await GetActiveSemesterAsync();
        if (semester == null) return Array.Empty<AvailableCourseDto>();
        return await GetRegistrationCoursesAsync(student.Id, semester.Id);
    }

    private async Task<List<AvailableCourseDto>> GetRegistrationCoursesAsync(Guid studentId, Guid semesterId)
    {
        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync())
            .Where(c => !c.IsDeleted).ToDictionary(c => c.Id);
        var departments = (await _unitOfWork.Repository<Department>().GetAllAsync())
            .ToDictionary(d => d.Id);
        var faculties = (await _unitOfWork.Repository<Faculty>().GetAllAsync())
            .ToDictionary(f => f.Id);
        var lecturerIds = faculties.Values.Select(f => f.UserId).ToArray();
        var users = lecturerIds.Length == 0
            ? new Dictionary<string, AppUser>()
            : (await _unitOfWork.Repository<AppUser>().FindAsync(u => lecturerIds.Contains(u.Id)))
                .ToDictionary(u => u.Id);
        var history = await GetEnrollmentHistoryAsync(studentId);

        return courses.Values.Select(course =>
        {
            faculties.TryGetValue(course.AssignedFacultyId ?? Guid.Empty, out var faculty);
            users.TryGetValue(faculty?.UserId ?? string.Empty, out var lecturer);
            departments.TryGetValue(course.DepartmentId, out var department);
            var current = history[course.Id].Where(e => e.SemesterId == semesterId);

            return new AvailableCourseDto
            {
                CourseId = course.Id,
                Code = course.Code,
                Title = course.Title,
                Credits = course.Credits,
                DepartmentName = department?.Name ?? "N/A",
                LecturerName = lecturer == null
                    ? "Chưa phân công"
                    : $"{faculty?.Title} {lecturer.FirstName} {lecturer.LastName}".Trim(),
                IsEnrolled = current.Any(),
                HasGrade = current.Any(e => e.Grade.HasValue),
                MissingPrerequisite = MeetsPrerequisite(course, history)
                    ? null
                    : courses.GetValueOrDefault(course.PrerequisiteCourseId!.Value)?.Code ?? "môn tiên quyết"
            };
        }).ToList();
    }

    public async Task<RegistrationPageDto> GetRegistrationPageAsync(string userId, string? searchTerm, int page, int pageSize)
    {
        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return new RegistrationPageDto();

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 50);
        var activeSemester = await GetActiveSemesterAsync();
        if (activeSemester == null)
        {
            return new RegistrationPageDto
            {
                SearchTerm = searchTerm?.Trim() ?? string.Empty,
                PageSize = pageSize
            };
        }

        var courseDtos = await GetRegistrationCoursesAsync(student.Id, activeSemester.Id);
        var registeredCourses = courseDtos.Where(c => c.IsEnrolled).ToList();
        var normalizedSearch = searchTerm?.Trim() ?? string.Empty;
        var filteredCourses = string.IsNullOrWhiteSpace(normalizedSearch)
            ? courseDtos
            : courseDtos.Where(c =>
                c.Code.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                c.Title.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                c.DepartmentName.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                c.LecturerName.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase))
                .ToList();

        var totalPages = (int)Math.Ceiling(filteredCourses.Count / (double)pageSize);
        totalPages = Math.Max(1, totalPages);
        page = Math.Min(page, totalPages);

        return new RegistrationPageDto
        {
            Courses = filteredCourses
                .OrderBy(c => c.Code)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList(),
            RegisteredCourses = registeredCourses.OrderBy(c => c.Code).ToList(),
            ActiveSemesterName = activeSemester.Name,
            SearchTerm = normalizedSearch,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages
        };
    }

    public async Task<bool> EnrollInCourseAsync(string userId, Guid courseId)
    {
        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return false;

        var activeSemester = await GetActiveSemesterAsync();
        if (activeSemester == null) return false;

        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(courseId);
        if (course == null || course.IsDeleted) return false;

        var history = await GetEnrollmentHistoryAsync(student.Id);
        if (history[courseId].Any(e => e.SemesterId == activeSemester.Id) ||
            !MeetsPrerequisite(course, history)) return false;

        var enrollment = new Enrollment
        {
            StudentId = student.Id,
            CourseId = courseId,
            SemesterId = activeSemester.Id,
            EnrollmentDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Enrollment>().AddAsync(enrollment);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> DropCourseAsync(string userId, Guid courseId)
    {
        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return false;

        var activeSemester = await GetActiveSemesterAsync();
        if (activeSemester == null) return false;

        var enrollments = await _unitOfWork.Repository<Enrollment>()
            .FindAsync(e => e.StudentId == student.Id && e.CourseId == courseId &&
                e.SemesterId == activeSemester.Id && !e.IsDeleted);

        var enrollment = enrollments.FirstOrDefault();
        if (enrollment == null || enrollment.Grade.HasValue) return false;

        _unitOfWork.Repository<Enrollment>().Remove(enrollment);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<IEnumerable<MyGradeDto>> GetMyGradesAsync(string userId)
    {
        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return new List<MyGradeDto>();

        var enrollments = await _unitOfWork.Repository<Enrollment>()
            .FindAsync(e => e.StudentId == student.Id && !e.IsDeleted);
        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync()).ToDictionary(c => c.Id);
        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync()).ToDictionary(s => s.Id);

        return enrollments
            .OrderByDescending(e => semesters.GetValueOrDefault(e.SemesterId)?.StartDate)
            .ThenBy(e => courses.GetValueOrDefault(e.CourseId)?.Code)
            .Select(e =>
            {
                var course = courses.GetValueOrDefault(e.CourseId);
                return new MyGradeDto
                {
                    CourseCode = course?.Code ?? "N/A",
                    CourseTitle = course?.Title ?? "N/A",
                    Credits = course?.Credits ?? 0,
                    SemesterId = e.SemesterId,
                    SemesterName = semesters.GetValueOrDefault(e.SemesterId)?.Name ?? "N/A",
                    Grade = e.Grade
                };
            }).ToList();
    }
}
