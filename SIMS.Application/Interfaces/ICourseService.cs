using SIMS.Application.DTOs;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface ICourseService
{
    Task<PagedResult<CourseDto>> GetCoursesAsync(CourseFilterParams filterParams);
    Task<IEnumerable<CourseDto>> GetAllCoursesAsync();
    Task<IEnumerable<Course>> GetPrerequisitesAsync(Guid? excludeId = null);
    Task<Course?> GetCourseByIdAsync(Guid id);
    Task<bool> CreateCourseAsync(CreateCourseDto dto);
    Task<bool> UpdateCourseAsync(UpdateCourseDto dto);
    Task<bool> DeleteCourseAsync(Guid id);
    Task<IEnumerable<Department>> GetDepartmentsAsync();
    Task<IEnumerable<Faculty>> GetFacultiesAsync();
}
