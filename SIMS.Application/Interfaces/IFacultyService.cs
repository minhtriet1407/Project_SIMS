using SIMS.Application.DTOs;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface IFacultyService
{
    Task<IEnumerable<Course>> GetAssignedCoursesAsync(string userId);
    Task<LecturerDashboardDto> GetDashboardDataAsync(string userId);
    Task<PagedResult<LecturerClassListItemDto>> GetMyClassesAsync(string userId, LecturerClassFilterParams? filter = null);
    Task<LecturerClassDetailDto?> GetMyClassDetailAsync(string userId, Guid courseId);
    Task<Course?> GetCourseByIdAsync(Guid courseId);
    Task<IEnumerable<CourseGradeDto>> GetCourseGradesAsync(Guid courseId);
    Task<bool> UpdateGradesAsync(Guid courseId, IReadOnlyCollection<CourseGradeUpdateDto> updates);
}
