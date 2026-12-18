using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class AdminDashboardService : IAdminDashboardService
{
    private readonly IUnitOfWork _unitOfWork;

    public AdminDashboardService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<AdminDashboardDto> GetDashboardDataAsync()
    {
        var dto = new AdminDashboardDto();

        // 1. Fetch raw data from repositories
        var rawStudents = await _unitOfWork.Repository<Student>().GetAllAsync();
        var students = rawStudents?.Where(s => !s.IsDeleted).ToList() ?? new List<Student>();

        var rawFaculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        var faculties = rawFaculties?.Where(f => !f.IsDeleted).ToList() ?? new List<Faculty>();

        var rawDepartments = await _unitOfWork.Repository<Department>().GetAllAsync();
        var departments = rawDepartments?.Where(d => !d.IsDeleted).ToList() ?? new List<Department>();

        var rawCourses = await _unitOfWork.Repository<Course>().GetAllAsync();
        var courses = rawCourses?.Where(c => !c.IsDeleted).ToList() ?? new List<Course>();

        var rawEnrollments = await _unitOfWork.Repository<Enrollment>().GetAllAsync();
        var enrollments = rawEnrollments?.Where(e => !e.IsDeleted).ToList() ?? new List<Enrollment>();

        var rawSemesters = await _unitOfWork.Repository<Semester>().GetAllAsync();
        var semesters = rawSemesters?.Where(s => !s.IsDeleted).ToList() ?? new List<Semester>();

        var rawUsers = await _unitOfWork.Repository<AppUser>().GetAllAsync();
        var users = rawUsers?.ToList() ?? new List<AppUser>();

        var rawAuditLogs = await _unitOfWork.Repository<AuditLog>().GetAllAsync();
        var auditLogs = rawAuditLogs?.Where(a => !a.IsDeleted).ToList() ?? new List<AuditLog>();

        // 2. Compute Primary Statistics
        dto.TotalStudents = students.Count;
        dto.TotalLecturers = faculties.Count;
        dto.TotalFaculties = departments.Count;
        dto.TotalCourses = courses.Count;
        dto.TotalEnrollments = enrollments.Count;

        var activeSemester = semesters.FirstOrDefault(s => s.IsActive) ?? semesters.FirstOrDefault();
        dto.ActiveSemesterName = activeSemester?.Name ?? "Chưa có kỳ học mở";

        var gradedEnrollments = enrollments.Where(e => e.Grade.HasValue).ToList();
        dto.AverageGrade = gradedEnrollments.Count > 0 
            ? Math.Round(gradedEnrollments.Average(e => e.Grade!.Value), 1) 
            : 0.0;

        // 3. Students by Department (Chart 1)
        foreach (var dept in departments)
        {
            var count = students.Count(s => s.DepartmentId == dept.Id);
            var pct = students.Count > 0 ? Math.Round((count * 100.0) / students.Count, 1) : 0;
            dto.StudentsByDepartment.Add(new DepartmentStudentStatDto
            {
                DepartmentCode = dept.Code,
                DepartmentName = dept.Name,
                StudentCount = count,
                Percentage = pct
            });
        }

        // 4. Course Enrollment Stats (Chart 2)
        foreach (var course in courses)
        {
            var count = enrollments.Count(e => e.CourseId == course.Id);
            dto.CourseEnrollmentStats.Add(new CourseEnrollmentStatDto
            {
                CourseCode = course.Code,
                CourseTitle = course.Title,
                Credits = course.Credits,
                EnrolledCount = count
            });
        }

        // 5. Recent System Activities
        if (auditLogs.Count > 0)
        {
            foreach (var log in auditLogs.OrderByDescending(l => l.CreatedAt).Take(8))
            {
                dto.RecentActivities.Add(new RecentActivityDto
                {
                    Title = $"{log.Action} {log.EntityName}",
                    Description = !string.IsNullOrWhiteSpace(log.Changes) ? log.Changes : $"Thực hiện trên đối tượng #{log.EntityId}",
                    Timestamp = log.CreatedAt,
                    Category = log.EntityName,
                    BadgeClass = log.Action.ToLower() switch
                    {
                        "create" => "badge-success-subtle",
                        "update" => "badge-primary-subtle",
                        "delete" => "badge-danger-subtle",
                        _ => "badge-secondary-subtle"
                    },
                    IconClass = log.Action.ToLower() switch
                    {
                        "create" => "bi-plus-circle-fill",
                        "update" => "bi-pencil-square",
                        "delete" => "bi-trash-fill",
                        _ => "bi-clock-history"
                    }
                });
            }
        }
        else
        {
            // Derive real recent activities from recent enrollments and student registrations
            var recentActivities = new List<RecentActivityDto>();

            var recentEnrollments = enrollments.OrderByDescending(e => e.EnrollmentDate).Take(5).ToList();
            foreach (var e in recentEnrollments)
            {
                var st = students.FirstOrDefault(s => s.Id == e.StudentId);
                var co = courses.FirstOrDefault(c => c.Id == e.CourseId);
                var studentUser = users.FirstOrDefault(u => u.Id == st?.UserId);
                var studentDisplayName = studentUser != null 
                    ? $"{studentUser.FirstName} {studentUser.LastName}" 
                    : (st?.StudentId ?? "Sinh viên");

                recentActivities.Add(new RecentActivityDto
                {
                    Title = "Đăng ký học phần mới",
                    Description = $"{studentDisplayName} ({st?.StudentId}) đăng ký môn {co?.Code} - {co?.Title}",
                    Timestamp = e.EnrollmentDate,
                    Category = "Enrollment",
                    BadgeClass = "badge-primary-subtle",
                    IconClass = "bi-journal-check"
                });
            }

            var recentStudentProfiles = students.OrderByDescending(s => s.CreatedAt).Take(4).ToList();
            foreach (var s in recentStudentProfiles)
            {
                var dept = departments.FirstOrDefault(d => d.Id == s.DepartmentId);
                var u = users.FirstOrDefault(usr => usr.Id == s.UserId);
                var fullName = u != null ? $"{u.FirstName} {u.LastName}" : s.StudentId;

                recentActivities.Add(new RecentActivityDto
                {
                    Title = "Hồ sơ sinh viên mới",
                    Description = $"Tạo hồ sơ sinh viên {fullName} mã {s.StudentId} thuộc khoa {dept?.Name ?? "N/A"}",
                    Timestamp = s.CreatedAt,
                    Category = "Student",
                    BadgeClass = "badge-success-subtle",
                    IconClass = "bi-person-plus-fill"
                });
            }

            dto.RecentActivities = recentActivities.OrderByDescending(a => a.Timestamp).Take(8).ToList();
        }

        // 6. Recent Students List
        var recentStudentsQuery = students
            .OrderByDescending(s => s.EnrollmentDate != default ? s.EnrollmentDate : s.CreatedAt)
            .Take(6);

        foreach (var s in recentStudentsQuery)
        {
            var user = users.FirstOrDefault(u => u.Id == s.UserId);
            var dept = departments.FirstOrDefault(d => d.Id == s.DepartmentId);

            dto.RecentStudents.Add(new RecentStudentSummaryDto
            {
                StudentId = s.StudentId,
                FullName = user != null ? $"{user.FirstName} {user.LastName}".Trim() : "N/A",
                Email = user?.Email ?? "N/A",
                DepartmentName = dept?.Name ?? "N/A",
                EnrollmentDate = s.EnrollmentDate != default ? s.EnrollmentDate : s.CreatedAt
            });
        }

        return dto;
    }
}
