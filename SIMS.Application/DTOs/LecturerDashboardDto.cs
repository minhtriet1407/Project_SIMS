namespace SIMS.Application.DTOs;

public class LecturerDashboardDto
{
    public string LecturerName { get; set; } = string.Empty;
    public string LecturerCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string CurrentSemesterName { get; set; } = "No active semester";
    public int MyClassesCount { get; set; }
    public int TotalStudentsInMyClasses { get; set; }
    public int CoursesTeachingCount { get; set; }
    public int ClassesThisWeek { get; set; }
    public List<LecturerClassSummaryDto> AssignedCourses { get; set; } = new();
    public List<LecturerScheduleItemDto> UpcomingSchedule { get; set; } = new();
    public List<LecturerRecentActivityDto> RecentActivities { get; set; } = new();
}

public class LecturerClassSummaryDto
{
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string FacultyName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
}

public class LecturerScheduleItemDto
{
    public DateTime Date { get; set; }
    public string Time { get; set; } = "TBD";
    public string ClassName { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string Room { get; set; } = "No room data";
}

public class LecturerRecentActivityDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
