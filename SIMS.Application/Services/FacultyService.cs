using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class FacultyService : IFacultyService
{
    private readonly IUnitOfWork _unitOfWork;

    public FacultyService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<Course>> GetAssignedCoursesAsync(string userId)
    {
        var faculties = await _unitOfWork.Repository<Faculty>().FindAsync(f => f.UserId == userId);
        var faculty = faculties.FirstOrDefault();

        if (faculty == null) return new List<Course>();

        var courses = await _unitOfWork.Repository<Course>().FindAsync(c => c.AssignedFacultyId == faculty.Id);
        return courses;
    }

    public async Task<LecturerDashboardDto> GetDashboardDataAsync(string userId)
    {
        var dto = new LecturerDashboardDto();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return dto;
        }

        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToList();
        var currentUser = users.FirstOrDefault(u => u.Id == userId);
        if (currentUser == null)
        {
            return dto;
        }

        var faculties = (await _unitOfWork.Repository<Faculty>().GetAllAsync()).Where(f => !f.IsDeleted).ToList();
        var faculty = faculties.FirstOrDefault(f => f.UserId == userId);
        if (faculty == null)
        {
            return dto;
        }

        var department = (await _unitOfWork.Repository<Department>().GetAllAsync())
            .FirstOrDefault(d => d.Id == faculty.DepartmentId && !d.IsDeleted);

        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync())
            .Where(c => !c.IsDeleted && c.AssignedFacultyId == faculty.Id)
            .OrderBy(c => c.Code)
            .ToList();

        var enrollments = (await _unitOfWork.Repository<Enrollment>().GetAllAsync())
            .Where(e => !e.IsDeleted)
            .ToList();

        var students = (await _unitOfWork.Repository<Student>().GetAllAsync())
            .Where(s => !s.IsDeleted)
            .ToList();

        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync())
            .Where(s => !s.IsDeleted)
            .ToList();

        var activeSemester = semesters.FirstOrDefault(s => s.IsActive)
            ?? semesters.OrderByDescending(s => s.StartDate).FirstOrDefault();

        dto.LecturerName = !string.IsNullOrWhiteSpace(currentUser.FirstName) || !string.IsNullOrWhiteSpace(currentUser.LastName)
            ? $"{currentUser.FirstName} {currentUser.LastName}".Trim()
            : currentUser.Email ?? "Lecturer";
        dto.LecturerCode = faculty.FacultyId;
        dto.DepartmentName = department?.Name ?? "Department not assigned";
        dto.CurrentSemesterName = activeSemester?.Name ?? "No active semester";
        dto.MyClassesCount = courses.Count;
        dto.CoursesTeachingCount = courses.Count;

        var assignedCourseIds = courses.Select(c => c.Id).ToHashSet();
        var studentIdsForAssignedCourses = enrollments
            .Where(e => assignedCourseIds.Contains(e.CourseId))
            .Select(e => e.StudentId)
            .Distinct()
            .ToHashSet();

        dto.TotalStudentsInMyClasses = studentIdsForAssignedCourses.Count;
        dto.ClassesThisWeek = activeSemester == null
            ? 0
            : courses.Count(c => enrollments.Any(e => e.CourseId == c.Id && e.SemesterId == activeSemester.Id));

        foreach (var course in courses)
        {
            var courseEnrollments = enrollments.Where(e => e.CourseId == course.Id).ToList();
            var enrolledStudents = courseEnrollments.Select(e => e.StudentId).Distinct().Count();
            dto.AssignedCourses.Add(new LecturerClassSummaryDto
            {
                CourseId = course.Id,
                CourseCode = course.Code,
                CourseTitle = course.Title,
                ClassName = course.Title,
                FacultyName = faculty.FacultyId,
                StudentCount = enrolledStudents
            });
        }

        if (activeSemester != null)
        {
            foreach (var course in courses.Take(3))
            {
                dto.UpcomingSchedule.Add(new LecturerScheduleItemDto
                {
                    Date = activeSemester.StartDate.Date,
                    Time = "Class period TBD",
                    ClassName = course.Title,
                    CourseTitle = course.Title,
                    Room = "Room data not available in current schema"
                });
            }
        }

        var relevantEnrollments = enrollments
            .Where(e => assignedCourseIds.Contains(e.CourseId))
            .OrderByDescending(e => e.EnrollmentDate)
            .Take(4)
            .ToList();

        foreach (var enrollment in relevantEnrollments)
        {
            var student = students.FirstOrDefault(s => s.Id == enrollment.StudentId);
            var studentDisplay = student != null ? student.StudentId : "Student";
            var course = courses.FirstOrDefault(c => c.Id == enrollment.CourseId);
            dto.RecentActivities.Add(new LecturerRecentActivityDto
            {
                Title = "Enrollment activity",
                Description = $"{studentDisplay} enrolled in {course?.Code ?? "course"}.",
                Timestamp = enrollment.EnrollmentDate
            });
        }

        if (!dto.UpcomingSchedule.Any())
        {
            dto.UpcomingSchedule.Add(new LecturerScheduleItemDto
            {
                Date = DateTime.UtcNow.Date,
                Time = "No schedule data",
                ClassName = "No teaching sessions recorded",
                CourseTitle = "Current schema does not include timetable data",
                Room = "N/A"
            });
        }

        if (!dto.RecentActivities.Any())
        {
            dto.RecentActivities.Add(new LecturerRecentActivityDto
            {
                Title = "No recent activity",
                Description = "No teaching activity records were found for your assigned courses in the current database.",
                Timestamp = DateTime.UtcNow
            });
        }

        return dto;
    }

    public async Task<PagedResult<LecturerClassListItemDto>> GetMyClassesAsync(string userId, LecturerClassFilterParams? filter = null)
    {
        filter ??= new LecturerClassFilterParams();

        var result = new PagedResult<LecturerClassListItemDto>
        {
            PageNumber = filter.Page > 0 ? filter.Page : 1,
            PageSize = filter.PageSize > 0 ? filter.PageSize : 10
        };

        if (string.IsNullOrWhiteSpace(userId))
        {
            return result;
        }

        var faculty = (await _unitOfWork.Repository<Faculty>().GetAllAsync())
            .FirstOrDefault(f => f.UserId == userId && !f.IsDeleted);

        if (faculty == null)
        {
            return result;
        }

        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync())
            .Where(c => !c.IsDeleted && c.AssignedFacultyId == faculty.Id)
            .OrderBy(c => c.Code)
            .ToList();

        var enrollments = (await _unitOfWork.Repository<Enrollment>().GetAllAsync())
            .Where(e => !e.IsDeleted)
            .ToList();

        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync())
            .Where(s => !s.IsDeleted)
            .ToList();

        var items = courses.Select(course =>
        {
            var courseEnrollments = enrollments.Where(e => e.CourseId == course.Id).ToList();
            var studentIds = courseEnrollments.Select(e => e.StudentId).Distinct().ToHashSet();
            var matchingSemester = semesters
                .Where(s => courseEnrollments.Any(e => e.SemesterId == s.Id))
                .OrderByDescending(s => s.StartDate)
                .FirstOrDefault()
                ?? semesters.FirstOrDefault(s => s.IsActive)
                ?? semesters.OrderByDescending(s => s.StartDate).FirstOrDefault();

            return new LecturerClassListItemDto
            {
                CourseId = course.Id,
                SemesterId = matchingSemester?.Id,
                ClassCode = course.Code,
                ClassName = course.Title,
                CourseName = course.Title,
                FacultyName = faculty.FacultyId,
                SemesterName = matchingSemester?.Name ?? "No semester assigned",
                StudentCount = studentIds.Count,
                ScheduleText = matchingSemester == null ? "No schedule data in schema" : $"Semester: {matchingSemester.Name}"
            };
        }).ToList();

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var searchTerm = filter.SearchTerm.Trim();
            items = items
                .Where(item => item.ClassCode.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                    || item.ClassName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (filter.CourseId.HasValue)
        {
            items = items.Where(item => item.CourseId == filter.CourseId.Value).ToList();
        }

        if (filter.SemesterId.HasValue)
        {
            items = items.Where(item => item.SemesterId == filter.SemesterId.Value).ToList();
        }

        var totalItems = items.Count;
        var sortOrder = string.Equals(filter.SortOrder, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";

        items = (filter.SortBy ?? "classCode") switch
        {
            "className" => sortOrder == "desc"
                ? items.OrderByDescending(i => i.ClassName).ThenByDescending(i => i.ClassCode).ToList()
                : items.OrderBy(i => i.ClassName).ThenBy(i => i.ClassCode).ToList(),
            "studentCount" => sortOrder == "desc"
                ? items.OrderByDescending(i => i.StudentCount).ThenBy(i => i.ClassCode).ToList()
                : items.OrderBy(i => i.StudentCount).ThenBy(i => i.ClassCode).ToList(),
            "semester" => sortOrder == "desc"
                ? items.OrderByDescending(i => i.SemesterName).ThenBy(i => i.ClassCode).ToList()
                : items.OrderBy(i => i.SemesterName).ThenBy(i => i.ClassCode).ToList(),
            _ => sortOrder == "desc"
                ? items.OrderByDescending(i => i.ClassCode).ThenByDescending(i => i.ClassName).ToList()
                : items.OrderBy(i => i.ClassCode).ThenBy(i => i.ClassName).ToList()
        };

        var page = filter.Page > 0 ? filter.Page : 1;
        var pageSize = filter.PageSize > 0 ? filter.PageSize : 10;
        var pagedItems = items
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        result.Items = pagedItems;
        result.TotalItems = totalItems;
        result.PageNumber = page;
        result.PageSize = pageSize;
        result.TotalCoursesCount = courses.Count;
        result.TotalStudentsCount = courses.Sum(c => enrollments.Count(e => e.CourseId == c.Id && !e.IsDeleted));
        result.ActiveCoursesCount = courses.Count;

        return result;
    }

    public async Task<LecturerClassDetailDto?> GetMyClassDetailAsync(string userId, Guid courseId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        var faculty = (await _unitOfWork.Repository<Faculty>().GetAllAsync())
            .FirstOrDefault(f => f.UserId == userId && !f.IsDeleted);

        if (faculty == null)
        {
            return null;
        }

        var course = (await _unitOfWork.Repository<Course>().GetAllAsync())
            .FirstOrDefault(c => c.Id == courseId && !c.IsDeleted && c.AssignedFacultyId == faculty.Id);

        if (course == null)
        {
            return null;
        }

        var department = (await _unitOfWork.Repository<Department>().GetAllAsync())
            .FirstOrDefault(d => d.Id == course.DepartmentId && !d.IsDeleted);

        var enrollments = (await _unitOfWork.Repository<Enrollment>().GetAllAsync())
            .Where(e => e.CourseId == course.Id && !e.IsDeleted)
            .ToList();

        var studentIds = enrollments.Select(e => e.StudentId).Distinct().ToList();
        var students = (await _unitOfWork.Repository<Student>().GetAllAsync())
            .Where(s => !s.IsDeleted && studentIds.Contains(s.Id))
            .ToList();

        var userProfiles = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToList();
        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync())
            .Where(s => !s.IsDeleted)
            .ToList();

        var activeSemester = semesters
            .Where(s => enrollments.Any(e => e.SemesterId == s.Id))
            .OrderByDescending(s => s.StartDate)
            .FirstOrDefault()
            ?? semesters.FirstOrDefault(s => s.IsActive)
            ?? semesters.OrderByDescending(s => s.StartDate).FirstOrDefault();

        var detail = new LecturerClassDetailDto
        {
            CourseId = course.Id,
            ClassCode = course.Code,
            ClassName = course.Title,
            CourseName = course.Title,
            FacultyName = faculty.FacultyId,
            DepartmentName = department?.Name ?? "Department not assigned",
            SemesterName = activeSemester?.Name ?? "No semester assigned",
            StudentCount = students.Count,
            ScheduleText = activeSemester == null ? "No schedule data in current schema." : $"{activeSemester.Name} - schedule managed outside of current schema.",
        };

        foreach (var student in students.OrderBy(s => s.StudentId))
        {
            var user = userProfiles.FirstOrDefault(u => u.Id == student.UserId);
            var fullName = string.IsNullOrWhiteSpace(user?.FirstName) && string.IsNullOrWhiteSpace(user?.LastName)
                ? student.StudentId
                : $"{user?.FirstName} {user?.LastName}".Trim();

            var studentDepartment = (await _unitOfWork.Repository<Department>().GetAllAsync())
                .FirstOrDefault(d => d.Id == student.DepartmentId && !d.IsDeleted);

            detail.Students.Add(new LecturerClassStudentDto
            {
                StudentId = student.Id,
                StudentCode = student.StudentId,
                StudentName = fullName,
                Email = user?.Email ?? "No email available",
                DepartmentName = studentDepartment?.Name ?? "Department not assigned",
                ClassInfo = course.Title,
                Status = enrollments.Any(e => e.StudentId == student.Id && e.CourseId == course.Id) ? "Active" : "Inactive"
            });
        }

        return detail;
    }

    public async Task<Course?> GetCourseByIdAsync(Guid courseId)
    {
        return await _unitOfWork.Repository<Course>().GetByIdAsync(courseId);
    }

    public async Task<IEnumerable<CourseGradeDto>> GetCourseGradesAsync(Guid courseId)
    {
        var enrollments = (await _unitOfWork.Repository<Enrollment>()
            .FindAsync(e => e.CourseId == courseId && !e.IsDeleted)).ToList();
        if (enrollments.Count == 0) return Array.Empty<CourseGradeDto>();

        var studentIds = enrollments.Select(e => e.StudentId).Distinct().ToArray();
        var students = (await _unitOfWork.Repository<Student>()
            .FindAsync(s => studentIds.Contains(s.Id) && !s.IsDeleted)).ToDictionary(s => s.Id);
        var userIds = students.Values.Select(s => s.UserId).ToArray();
        var users = userIds.Length == 0
            ? new Dictionary<string, AppUser>()
            : (await _unitOfWork.Repository<AppUser>().FindAsync(u => userIds.Contains(u.Id)))
                .ToDictionary(u => u.Id);
        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync())
            .Where(s => !s.IsDeleted).ToDictionary(s => s.Id);

        var result = new List<CourseGradeDto>();
        foreach (var enrollment in enrollments.OrderByDescending(e => semesters.GetValueOrDefault(e.SemesterId)?.StartDate)
                     .ThenBy(e => students.GetValueOrDefault(e.StudentId)?.StudentId))
        {
            if (!students.TryGetValue(enrollment.StudentId, out var student) ||
                !semesters.TryGetValue(enrollment.SemesterId, out var semester)) continue;

            var user = users.GetValueOrDefault(student.UserId ?? string.Empty);
            var name = $"{user?.FirstName} {user?.LastName}".Trim();
            result.Add(new CourseGradeDto
            {
                EnrollmentId = enrollment.Id,
                StudentId = student.Id,
                StudentCode = student.StudentId,
                StudentName = name.Length == 0 ? student.StudentId : name,
                SemesterName = semester.Name,
                Grade = enrollment.Grade
            });
        }

        return result;
    }

    public async Task<bool> UpdateGradesAsync(Guid courseId, IReadOnlyCollection<CourseGradeUpdateDto> updates)
    {
        if (courseId == Guid.Empty || updates.Count == 0) return false;

        var grades = new Dictionary<Guid, double?>();
        foreach (var update in updates)
        {
            if (update.EnrollmentId == Guid.Empty ||
                (update.Grade is double grade && (!double.IsFinite(grade) || grade is < 0 or > 10)) ||
                !grades.TryAdd(update.EnrollmentId, update.Grade))
            {
                return false;
            }
        }

        // Validate the whole batch before changing any tracked enrollment.
        var ids = grades.Keys.ToArray();
        var repository = _unitOfWork.Repository<Enrollment>();
        var enrollments = (await repository.FindAsync(e =>
            e.CourseId == courseId && ids.Contains(e.Id) && !e.IsDeleted &&
            e.Student != null && !e.Student.IsDeleted && e.Semester != null && !e.Semester.IsDeleted)).ToList();
        if (enrollments.Count != grades.Count) return false;

        var changed = false;
        foreach (var enrollment in enrollments)
        {
            if (enrollment.Grade == grades[enrollment.Id]) continue;
            enrollment.Grade = grades[enrollment.Id];
            repository.Update(enrollment);
            changed = true;
        }

        return !changed || await _unitOfWork.CompleteAsync() > 0;
    }
}
