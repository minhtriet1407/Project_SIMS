namespace SIMS.Application.DTOs;

public class LecturerClassFilterParams
{
    public string? SearchTerm { get; set; }
    public Guid? CourseId { get; set; }
    public Guid? SemesterId { get; set; }
    public string? SortBy { get; set; } = "classCode";
    public string? SortOrder { get; set; } = "asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class LecturerClassListItemDto
{
    public Guid CourseId { get; set; }
    public Guid? SemesterId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string FacultyName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public string ScheduleText { get; set; } = string.Empty;
}

public class LecturerClassStudentDto
{
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string ClassInfo { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public class LecturerClassDetailDto
{
    public Guid CourseId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string FacultyName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public string ScheduleText { get; set; } = "Schedule data is not available in the current schema.";
    public List<LecturerClassStudentDto> Students { get; set; } = new();
    public string SearchTerm { get; set; } = string.Empty;
    public string StatusFilter { get; set; } = "all";
}
