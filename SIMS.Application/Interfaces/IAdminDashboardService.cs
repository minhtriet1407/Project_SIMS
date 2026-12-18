using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IAdminDashboardService
{
    Task<AdminDashboardDto> GetDashboardDataAsync();
}
