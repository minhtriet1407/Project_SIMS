namespace SIMS.Application.DTOs;

public class AdminDashboardDto
{
    public int TotalStudents { get; set; }
    public int TotalLecturers { get; set; }
    public int TotalFaculties { get; set; }
    public int TotalCourses { get; set; }
    public int TotalEnrollments { get; set; }
    public string ActiveSemesterName { get; set; } = string.Empty;
    public double AverageGrade { get; set; }

    public List<DepartmentStudentStatDto> StudentsByDepartment { get; set; } = new();
    public List<CourseEnrollmentStatDto> CourseEnrollmentStats { get; set; } = new();
    public List<RecentActivityDto> RecentActivities { get; set; } = new();
    public List<RecentStudentSummaryDto> RecentStudents { get; set; } = new();
}

public class DepartmentStudentStatDto
{
    public string DepartmentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public double Percentage { get; set; }
}

public class CourseEnrollmentStatDto
{
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int EnrolledCount { get; set; }
}

public class RecentActivityDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Category { get; set; } = string.Empty;
    public string BadgeClass { get; set; } = string.Empty;
    public string IconClass { get; set; } = string.Empty;
}

public class RecentStudentSummaryDto
{
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public DateTime EnrollmentDate { get; set; }
}
