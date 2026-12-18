using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IFacultyManagementService
{
    Task<PagedResult<FacultyDto>> GetFacultiesAsync(FacultyFilterParams filterParams);
    Task<FacultyDetailDto?> GetFacultyByIdAsync(Guid id);
    Task<(bool Success, string Message, Guid? Id)> CreateFacultyAsync(CreateFacultyDto dto);
    Task<(bool Success, string Message)> UpdateFacultyAsync(UpdateFacultyDto dto);
    Task<(bool CanDelete, string Message)> CanDeleteFacultyAsync(Guid id);
    Task<(bool Success, string Message)> DeleteFacultyAsync(Guid id);
}
