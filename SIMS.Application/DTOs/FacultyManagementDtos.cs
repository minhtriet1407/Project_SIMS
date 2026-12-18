using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class FacultyDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public int LecturerCount { get; set; }
    public int CourseCount { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class FacultyDetailDto : FacultyDto
{
    public List<LecturerSummaryDto> AssociatedLecturers { get; set; } = new();
    public List<StudentSummaryDto> AssociatedStudents { get; set; } = new();
    public List<CourseSummaryDto> AssociatedCourses { get; set; } = new();
}

public class LecturerSummaryDto
{
    public Guid Id { get; set; }
    public string FacultyId { get; set; } = string.Empty; // e.g. F123
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime HireDate { get; set; }
}

public class StudentSummaryDto
{
    public Guid Id { get; set; }
    public string StudentId { get; set; } = string.Empty; // e.g. SE12345
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime EnrollmentDate { get; set; }
}

public class CourseSummaryDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; }
}

public class CreateFacultyDto
{
    [Required(ErrorMessage = "Vui lòng nhập mã khoa.")]
    [StringLength(20, MinimumLength = 2, ErrorMessage = "Mã khoa phải từ 2 đến 20 ký tự.")]
    [Display(Name = "Mã Khoa / Ngành")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên khoa.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Tên khoa phải từ 2 đến 100 ký tự.")]
    [Display(Name = "Tên Khoa / Ngành")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự.")]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    [Display(Name = "Trạng thái hoạt động")]
    public bool IsActive { get; set; } = true;
}

public class UpdateFacultyDto
{
    [Required]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã khoa.")]
    [StringLength(20, MinimumLength = 2, ErrorMessage = "Mã khoa phải từ 2 đến 20 ký tự.")]
    [Display(Name = "Mã Khoa / Ngành")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên khoa.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Tên khoa phải từ 2 đến 100 ký tự.")]
    [Display(Name = "Tên Khoa / Ngành")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự.")]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    [Display(Name = "Trạng thái hoạt động")]
    public bool IsActive { get; set; } = true;
}

public class FacultyFilterParams
{
    public string? SearchTerm { get; set; }
    public string? Status { get; set; } = "all"; // all, active, inactive
    public string? SortBy { get; set; } = "code"; // code, name, students, lecturers, created
    public string? SortOrder { get; set; } = "asc"; // asc, desc
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalItems { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalItems / (PageSize > 0 ? PageSize : 10));
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;

    // Aggregate statistics across all faculties
    public int TotalFacultiesCount { get; set; }
    public int ActiveFacultiesCount { get; set; }
    public int TotalStudentsCount { get; set; }
    public int TotalLecturersCount { get; set; }

    // Course management stats
    public int TotalCoursesCount { get; set; }
    public int ActiveCoursesCount { get; set; }
    public int InactiveCoursesCount { get; set; }
    public int TotalCredits { get; set; }
}
