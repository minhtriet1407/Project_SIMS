using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class FacultyManagementService : IFacultyManagementService
{
    private readonly IUnitOfWork _unitOfWork;

    public FacultyManagementService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<FacultyDto>> GetFacultiesAsync(FacultyFilterParams filterParams)
    {
        // 1. Fetch raw data
        var allDepts = (await _unitOfWork.Repository<Department>().GetAllIncludingDeletedAsync()).ToList();
        var allStudents = (await _unitOfWork.Repository<Student>().GetAllAsync()).ToList();
        var allFaculties = (await _unitOfWork.Repository<Faculty>().GetAllAsync()).ToList();
        var allCourses = (await _unitOfWork.Repository<Course>().GetAllAsync()).ToList();

        // Compute overall summary statistics across all departments
        var totalFacultiesCount = allDepts.Count;
        var activeFacultiesCount = allDepts.Count(d => !d.IsDeleted);
        var totalStudentsCount = allStudents.Count(s => !s.IsDeleted);
        var totalLecturersCount = allFaculties.Count(f => !f.IsDeleted);

        // 2. Map to DTOs with real related counts
        var query = allDepts.Select(d => new FacultyDto
        {
            Id = d.Id,
            Code = d.Code,
            Name = d.Name,
            Description = d.Description,
            StudentCount = allStudents.Count(s => !s.IsDeleted && s.DepartmentId == d.Id),
            LecturerCount = allFaculties.Count(f => !f.IsDeleted && f.DepartmentId == d.Id),
            CourseCount = allCourses.Count(c => !c.IsDeleted && c.DepartmentId == d.Id),
            IsActive = !d.IsDeleted,
            CreatedAt = d.CreatedAt,
            UpdatedAt = d.UpdatedAt
        }).AsQueryable();

        // 3. Search filter
        if (!string.IsNullOrWhiteSpace(filterParams.SearchTerm))
        {
            var search = filterParams.SearchTerm.Trim().ToLower();
            query = query.Where(f => 
                f.Code.ToLower().Contains(search) || 
                f.Name.ToLower().Contains(search) ||
                (!string.IsNullOrEmpty(f.Description) && f.Description.ToLower().Contains(search)));
        }

        // 4. Status filter
        if (!string.IsNullOrWhiteSpace(filterParams.Status) && filterParams.Status.ToLower() != "all")
        {
            if (filterParams.Status.ToLower() == "active")
            {
                query = query.Where(f => f.IsActive);
            }
            else if (filterParams.Status.ToLower() == "inactive")
            {
                query = query.Where(f => !f.IsActive);
            }
        }

        // 5. Sorting
        var isAsc = string.Equals(filterParams.SortOrder, "asc", StringComparison.OrdinalIgnoreCase);
        query = (filterParams.SortBy?.ToLower()) switch
        {
            "name" => isAsc ? query.OrderBy(f => f.Name) : query.OrderByDescending(f => f.Name),
            "students" => isAsc ? query.OrderBy(f => f.StudentCount) : query.OrderByDescending(f => f.StudentCount),
            "lecturers" => isAsc ? query.OrderBy(f => f.LecturerCount) : query.OrderByDescending(f => f.LecturerCount),
            "created" => isAsc ? query.OrderBy(f => f.CreatedAt) : query.OrderByDescending(f => f.CreatedAt),
            _ => isAsc ? query.OrderBy(f => f.Code) : query.OrderByDescending(f => f.Code),
        };

        // 6. Pagination
        var totalFiltered = query.Count();
        var page = filterParams.Page < 1 ? 1 : filterParams.Page;
        var pageSize = filterParams.PageSize < 1 ? 10 : filterParams.PageSize;

        var items = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResult<FacultyDto>
        {
            Items = items,
            TotalItems = totalFiltered,
            PageNumber = page,
            PageSize = pageSize,
            TotalFacultiesCount = totalFacultiesCount,
            ActiveFacultiesCount = activeFacultiesCount,
            TotalStudentsCount = totalStudentsCount,
            TotalLecturersCount = totalLecturersCount
        };
    }

    public async Task<FacultyDetailDto?> GetFacultyByIdAsync(Guid id)
    {
        var dept = (await _unitOfWork.Repository<Department>().GetAllIncludingDeletedAsync()).FirstOrDefault(d => d.Id == id);
        if (dept == null) return null;

        var allStudents = (await _unitOfWork.Repository<Student>().GetAllAsync()).Where(s => !s.IsDeleted && s.DepartmentId == id).ToList();
        var allFaculties = (await _unitOfWork.Repository<Faculty>().GetAllAsync()).Where(f => !f.IsDeleted && f.DepartmentId == id).ToList();
        var allCourses = (await _unitOfWork.Repository<Course>().GetAllAsync()).Where(c => !c.IsDeleted && c.DepartmentId == id).ToList();
        var allUsers = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToList();

        var detail = new FacultyDetailDto
        {
            Id = dept.Id,
            Code = dept.Code,
            Name = dept.Name,
            Description = dept.Description,
            StudentCount = allStudents.Count,
            LecturerCount = allFaculties.Count,
            CourseCount = allCourses.Count,
            IsActive = !dept.IsDeleted,
            CreatedAt = dept.CreatedAt,
            UpdatedAt = dept.UpdatedAt
        };

        // Associated Lecturers
        foreach (var f in allFaculties)
        {
            var u = allUsers.FirstOrDefault(user => user.Id == f.UserId);
            detail.AssociatedLecturers.Add(new LecturerSummaryDto
            {
                Id = f.Id,
                FacultyId = f.FacultyId,
                FullName = u != null ? $"{u.FirstName} {u.LastName}".Trim() : f.FacultyId,
                Title = f.Title,
                Email = u?.Email ?? "N/A",
                HireDate = f.HireDate
            });
        }

        // Associated Students
        foreach (var s in allStudents)
        {
            var u = allUsers.FirstOrDefault(user => user.Id == s.UserId);
            detail.AssociatedStudents.Add(new StudentSummaryDto
            {
                Id = s.Id,
                StudentId = s.StudentId,
                FullName = u != null ? $"{u.FirstName} {u.LastName}".Trim() : s.StudentId,
                Email = u?.Email ?? "N/A",
                EnrollmentDate = s.EnrollmentDate
            });
        }

        // Associated Courses
        foreach (var c in allCourses)
        {
            detail.AssociatedCourses.Add(new CourseSummaryDto
            {
                Id = c.Id,
                Code = c.Code,
                Title = c.Title,
                Credits = c.Credits
            });
        }

        return detail;
    }

    public async Task<(bool Success, string Message, Guid? Id)> CreateFacultyAsync(CreateFacultyDto dto)
    {
        var code = dto.Code.Trim().ToUpperInvariant();
        var allDepts = await _unitOfWork.Repository<Department>().GetAllIncludingDeletedAsync();

        if (allDepts.Any(d => d.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
        {
            return (false, $"Mã khoa '{code}' đã tồn tại. Hãy kiểm tra cả các khoa tạm ngừng hoặc chọn mã khác.", null);
        }

        var newDept = new Department
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty,
            IsDeleted = !dto.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Department>().AddAsync(newDept);
        if (await _unitOfWork.CompleteAsync() == 0)
        {
            return (false, "Không thể lưu khoa mới. Vui lòng thử lại.", null);
        }

        return (true, $"Thêm mới Khoa '{newDept.Name}' ({newDept.Code}) thành công!", newDept.Id);
    }

    public async Task<(bool Success, string Message)> UpdateFacultyAsync(UpdateFacultyDto dto)
    {
        var allDepts = (await _unitOfWork.Repository<Department>().GetAllIncludingDeletedAsync()).ToList();
        var dept = allDepts.FirstOrDefault(d => d.Id == dto.Id);
        if (dept == null)
        {
            return (false, "Không tìm thấy thông tin khoa cần cập nhật.");
        }

        var code = dto.Code.Trim().ToUpperInvariant();
        if (allDepts.Any(d => d.Id != dto.Id && d.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
        {
            return (false, $"Mã khoa '{code}' đã được sử dụng bởi một khoa khác trong hệ thống.");
        }

        if (!dept.IsDeleted && !dto.IsActive)
        {
            var check = await CanDeleteFacultyAsync(dto.Id);
            if (!check.CanDelete) return (false, check.Message);
        }

        dept.Code = code;
        dept.Name = dto.Name.Trim();
        dept.Description = dto.Description?.Trim() ?? string.Empty;
        dept.IsDeleted = !dto.IsActive;
        dept.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Department>().Update(dept);
        if (await _unitOfWork.CompleteAsync() == 0)
        {
            return (false, "Không thể cập nhật khoa. Vui lòng thử lại.");
        }

        return (true, $"Cập nhật thông tin Khoa '{dept.Name}' thành công!");
    }

    public async Task<(bool CanDelete, string Message)> CanDeleteFacultyAsync(Guid id)
    {
        var dept = await _unitOfWork.Repository<Department>().GetByIdAsync(id);
        if (dept == null || dept.IsDeleted)
        {
            return (false, "Khoa không tồn tại hoặc đã tạm ngừng.");
        }

        var allStudents = (await _unitOfWork.Repository<Student>().GetAllAsync()).Where(s => !s.IsDeleted && s.DepartmentId == id).ToList();
        var allFaculties = (await _unitOfWork.Repository<Faculty>().GetAllAsync()).Where(f => !f.IsDeleted && f.DepartmentId == id).ToList();
        var allCourses = (await _unitOfWork.Repository<Course>().GetAllAsync()).Where(c => !c.IsDeleted && c.DepartmentId == id).ToList();

        var issues = new List<string>();
        if (allStudents.Count > 0)
        {
            issues.Add($"{allStudents.Count} sinh viên");
        }
        if (allFaculties.Count > 0)
        {
            issues.Add($"{allFaculties.Count} giảng viên");
        }
        if (allCourses.Count > 0)
        {
            issues.Add($"{allCourses.Count} học phần");
        }

        if (issues.Count > 0)
        {
            var relationsText = string.Join(", ", issues);
            return (false, $"Không thể tạm ngừng khoa '{dept.Name}' ({dept.Code}) vì còn {relationsText} trực thuộc. Vui lòng chuyển các dữ liệu này sang khoa khác trước.");
        }

        return (true, "Khoa không còn dữ liệu trực thuộc. Bạn có thể kích hoạt lại khoa trong phần chỉnh sửa.");
    }

    public async Task<(bool Success, string Message)> DeleteFacultyAsync(Guid id)
    {
        var check = await CanDeleteFacultyAsync(id);
        if (!check.CanDelete)
        {
            return (false, check.Message);
        }

        var dept = await _unitOfWork.Repository<Department>().GetByIdAsync(id);
        if (dept == null)
        {
            return (false, "Không tìm thấy khoa để tạm ngừng.");
        }

        dept.IsDeleted = true;
        dept.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Department>().Update(dept);
        if (await _unitOfWork.CompleteAsync() == 0)
        {
            return (false, "Không thể tạm ngừng khoa. Vui lòng thử lại.");
        }

        return (true, $"Đã tạm ngừng khoa '{dept.Name}' ({dept.Code}).");
    }
}
