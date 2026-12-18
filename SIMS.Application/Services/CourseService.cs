using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class CourseService : ICourseService
{
    private readonly IUnitOfWork _unitOfWork;

    public CourseService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<CourseDto>> GetCoursesAsync(CourseFilterParams filterParams)
    {
        filterParams ??= new CourseFilterParams();

        var allCourses = (await _unitOfWork.Repository<Course>().GetAllIncludingDeletedAsync()).ToList();
        var departments = (await _unitOfWork.Repository<Department>().GetAllAsync()).ToList();
        var faculties = (await _unitOfWork.Repository<Faculty>().GetAllAsync()).ToList();
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToList();
        var enrollments = (await _unitOfWork.Repository<Enrollment>().GetAllAsync()).ToList();

        var departmentLookup = departments.ToDictionary(d => d.Id);
        var facultyLookup = faculties.ToDictionary(f => f.Id);
        var userLookup = users.ToDictionary(u => u.Id);
        var studentCounts = enrollments
            .Where(e => !e.IsDeleted && (!filterParams.SemesterId.HasValue || e.SemesterId == filterParams.SemesterId))
            .GroupBy(e => e.CourseId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.StudentId).Distinct().Count());

        var mappedCourses = allCourses
            .Select(c =>
            {
                var department = departmentLookup.GetValueOrDefault(c.DepartmentId);
                var faculty = c.AssignedFacultyId.HasValue ? facultyLookup.GetValueOrDefault(c.AssignedFacultyId.Value) : null;
                var facultyUser = faculty?.UserId is string uid ? userLookup.GetValueOrDefault(uid) : null;

                return new CourseDto
                {
                    Id = c.Id,
                    Code = c.Code,
                    Title = c.Title,
                    Description = c.Description,
                    Credits = c.Credits,
                    DepartmentId = c.DepartmentId,
                    DepartmentName = department?.Name ?? "Unassigned",
                    AssignedFacultyId = c.AssignedFacultyId,
                    AssignedFacultyName = faculty != null ? (!string.IsNullOrWhiteSpace(facultyUser?.FirstName) ? $"{facultyUser.FirstName} {facultyUser.LastName}".Trim() : faculty.FacultyId) : "Unassigned",
                    PrerequisiteCourseId = c.PrerequisiteCourseId,
                    StudentCount = studentCounts.GetValueOrDefault(c.Id),
                    IsActive = !c.IsDeleted,
                    CreatedAt = c.CreatedAt
                };
            })
            .AsQueryable();

        var totalCourses = allCourses.Count();
        var activeCourses = allCourses.Count(c => !c.IsDeleted);
        var inactiveCourses = allCourses.Count(c => c.IsDeleted);
        var totalCredits = allCourses.Sum(c => c.Credits);

        if (!string.IsNullOrWhiteSpace(filterParams.SearchTerm))
        {
            var search = filterParams.SearchTerm.Trim();
            mappedCourses = mappedCourses.Where(c =>
                c.Code.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                c.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(c.Description) && c.Description.Contains(search, StringComparison.OrdinalIgnoreCase)));
        }

        if (filterParams.FacultyId.HasValue)
        {
            mappedCourses = mappedCourses.Where(c => c.AssignedFacultyId == filterParams.FacultyId.Value);
        }

        if (filterParams.SemesterId.HasValue)
        {
            mappedCourses = mappedCourses.Where(c => c.StudentCount > 0);
        }

        if (!string.IsNullOrWhiteSpace(filterParams.Status) && !filterParams.Status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var isActive = filterParams.Status.Equals("active", StringComparison.OrdinalIgnoreCase);
            mappedCourses = mappedCourses.Where(c => c.IsActive == isActive);
        }

        if (filterParams.Credits.HasValue)
        {
            mappedCourses = mappedCourses.Where(c => c.Credits == filterParams.Credits.Value);
        }

        var isAsc = string.Equals(filterParams.SortOrder, "asc", StringComparison.OrdinalIgnoreCase);
        mappedCourses = (filterParams.SortBy ?? "code").ToLowerInvariant() switch
        {
            "title" => isAsc ? mappedCourses.OrderBy(c => c.Title) : mappedCourses.OrderByDescending(c => c.Title),
            "credits" => isAsc ? mappedCourses.OrderBy(c => c.Credits) : mappedCourses.OrderByDescending(c => c.Credits),
            "department" => isAsc ? mappedCourses.OrderBy(c => c.DepartmentName) : mappedCourses.OrderByDescending(c => c.DepartmentName),
            "faculty" => isAsc ? mappedCourses.OrderBy(c => c.AssignedFacultyName) : mappedCourses.OrderByDescending(c => c.AssignedFacultyName),
            "status" => isAsc ? mappedCourses.OrderBy(c => c.IsActive) : mappedCourses.OrderByDescending(c => c.IsActive),
            _ => isAsc ? mappedCourses.OrderBy(c => c.Code) : mappedCourses.OrderByDescending(c => c.Code)
        };

        var page = filterParams.Page < 1 ? 1 : filterParams.Page;
        var pageSize = filterParams.PageSize < 1 ? 10 : filterParams.PageSize;

        var totalFiltered = mappedCourses.Count();
        var items = mappedCourses
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResult<CourseDto>
        {
            Items = items,
            TotalItems = totalFiltered,
            PageNumber = page,
            PageSize = pageSize,
            TotalCoursesCount = totalCourses,
            ActiveCoursesCount = activeCourses,
            InactiveCoursesCount = inactiveCourses,
            TotalCredits = totalCredits
        };
    }

    public async Task<IEnumerable<CourseDto>> GetAllCoursesAsync()
    {
        var result = await GetCoursesAsync(new CourseFilterParams { Status = "active", PageSize = int.MaxValue });
        return result.Items;
    }

    public async Task<IEnumerable<Course>> GetPrerequisitesAsync(Guid? excludeId = null)
    {
        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();
        return courses.Where(c => !c.IsDeleted && c.Id != excludeId).OrderBy(c => c.Code);
    }

    public async Task<Course?> GetCourseByIdAsync(Guid id)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(id);
        return course is { IsDeleted: false } ? course : null;
    }

    public async Task<bool> CreateCourseAsync(CreateCourseDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Code) || string.IsNullOrWhiteSpace(dto.Title))
        {
            return false;
        }

        var courseRepo = _unitOfWork.Repository<Course>();
        var existingCourses = (await courseRepo.GetAllAsync()).ToList();
        if (existingCourses.Any(c => !c.IsDeleted && c.Code.Equals(dto.Code.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (!await ValidCourseAsync(dto.DepartmentId, dto.AssignedFacultyId, dto.Credits,
                dto.PrerequisiteCourseId, existingCourses, null))
            return false;

        var course = new Course
        {
            Code = dto.Code.Trim(),
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty,
            Credits = dto.Credits,
            DepartmentId = dto.DepartmentId,
            AssignedFacultyId = dto.AssignedFacultyId,
            PrerequisiteCourseId = dto.PrerequisiteCourseId,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };

        await courseRepo.AddAsync(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> UpdateCourseAsync(UpdateCourseDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Title)) return false;

        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(dto.Id);
        if (course == null || course.IsDeleted) return false;

        var existingCourses = (await _unitOfWork.Repository<Course>().GetAllAsync()).ToList();
        if (existingCourses.Any(c => c.Id != dto.Id && !c.IsDeleted && c.Code.Equals(course.Code, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (!await ValidCourseAsync(dto.DepartmentId, dto.AssignedFacultyId, dto.Credits,
                dto.PrerequisiteCourseId, existingCourses, dto.Id))
            return false;

        course.Title = dto.Title.Trim();
        course.Description = dto.Description?.Trim() ?? string.Empty;
        course.Credits = dto.Credits;
        course.DepartmentId = dto.DepartmentId;
        course.AssignedFacultyId = dto.AssignedFacultyId;
        course.PrerequisiteCourseId = dto.PrerequisiteCourseId;
        course.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Course>().Update(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    private async Task<bool> ValidCourseAsync(Guid departmentId, Guid? facultyId, int credits,
        Guid? prerequisiteId, IEnumerable<Course> courses, Guid? courseId)
    {
        if (credits is < 1 or > 10 ||
            await _unitOfWork.Repository<Department>().GetByIdAsync(departmentId) is not { IsDeleted: false })
            return false;

        if (facultyId.HasValue &&
            await _unitOfWork.Repository<Faculty>().GetByIdAsync(facultyId.Value) is not { IsDeleted: false })
            return false;

        if (!prerequisiteId.HasValue) return true;

        var active = courses.Where(c => !c.IsDeleted).ToDictionary(c => c.Id);
        var visited = new HashSet<Guid>();
        while (prerequisiteId is Guid id)
        {
            if (id == courseId || !visited.Add(id) || !active.TryGetValue(id, out var prerequisite))
                return false;
            prerequisiteId = prerequisite.PrerequisiteCourseId;
        }
        return true;
    }

    public async Task<bool> DeleteCourseAsync(Guid id)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(id);
        if (course == null || course.IsDeleted) return false;

        var hasEnrollments = (await _unitOfWork.Repository<Enrollment>().GetAllAsync())
            .Any(e => e.CourseId == id && !e.IsDeleted);

        if (hasEnrollments || (await _unitOfWork.Repository<Course>().FindAsync(c => c.PrerequisiteCourseId == id && !c.IsDeleted)).Any())
        {
            return false;
        }

        course.IsDeleted = true;
        course.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Course>().Update(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<IEnumerable<Department>> GetDepartmentsAsync()
    {
        return (await _unitOfWork.Repository<Department>().GetAllAsync()).Where(d => !d.IsDeleted);
    }

    public async Task<IEnumerable<Faculty>> GetFacultiesAsync()
    {
        return (await _unitOfWork.Repository<Faculty>().GetAllAsync()).Where(f => !f.IsDeleted);
    }
}
