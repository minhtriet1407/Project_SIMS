using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class CourseDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Credits { get; set; }
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public Guid? AssignedFacultyId { get; set; }
    public string AssignedFacultyName { get; set; } = string.Empty;
    public Guid? PrerequisiteCourseId { get; set; }
    public int StudentCount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public class CourseFilterParams
{
    public string? SearchTerm { get; set; }
    public Guid? FacultyId { get; set; }
    public Guid? SemesterId { get; set; }
    public string? Status { get; set; } = "all";
    public int? Credits { get; set; }
    public string? SortBy { get; set; } = "code";
    public string? SortOrder { get; set; } = "asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class CreateCourseDto
{
    [Required(ErrorMessage = "Please enter a course code.")]
    [StringLength(20, MinimumLength = 2, ErrorMessage = "Course code must be 2 to 20 characters.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a course title.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Course title must be 3 to 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string? Description { get; set; }

    [Required, Range(1, 10, ErrorMessage = "Credits must be between 1 and 10.")]
    public int Credits { get; set; }

    [Required(ErrorMessage = "Please select a department.")]
    public Guid DepartmentId { get; set; }

    public Guid? AssignedFacultyId { get; set; }
    public Guid? PrerequisiteCourseId { get; set; }
}

public class UpdateCourseDto
{
    [Required]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Please enter a course title.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Course title must be 3 to 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string? Description { get; set; }

    [Required, Range(1, 10, ErrorMessage = "Credits must be between 1 and 10.")]
    public int Credits { get; set; }

    [Required(ErrorMessage = "Please select a department.")]
    public Guid DepartmentId { get; set; }

    public Guid? AssignedFacultyId { get; set; }
    public Guid? PrerequisiteCourseId { get; set; }
}
