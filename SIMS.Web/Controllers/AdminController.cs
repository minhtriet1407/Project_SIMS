using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class AdminController : Controller
{
    private readonly IAdminDashboardService _adminDashboardService;
    private readonly UserManager<AppUser> _userManager;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        IAdminDashboardService adminDashboardService,
        UserManager<AppUser> userManager,
        ILogger<AdminController> logger)
    {
        _adminDashboardService = adminDashboardService;
        _userManager = userManager;
        _logger = logger;
    }

    [HttpGet]
    [Route("Admin")]
    [Route("Admin/Dashboard")]
    [Route("Admin/Index")]
    public async Task<IActionResult> Index()
    {
        var adminUser = await _userManager.GetUserAsync(User);
        
        ViewBag.AdminName = adminUser != null && !string.IsNullOrWhiteSpace(adminUser.FirstName)
            ? $"{adminUser.FirstName} {adminUser.LastName}".Trim()
            : (User.Identity?.Name ?? "Quản trị viên hệ thống");
            
        ViewBag.AdminEmail = adminUser?.Email ?? "admin@sims.com";

        try
        {
            var data = await _adminDashboardService.GetDashboardDataAsync();
            return View(data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi xảy ra khi nạp dữ liệu thống kê bảng điều khiển Admin.");
            ViewBag.ErrorMessage = "Có lỗi xảy ra khi truy vấn dữ liệu từ máy chủ cơ sở dữ liệu. Vui lòng kiểm tra lại kết nối.";
            return View(new AdminDashboardDto());
        }
    }
}
