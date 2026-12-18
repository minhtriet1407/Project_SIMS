using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;
using System.Data;
using System.Data.Common;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Student")]
public class StudentPortalController : Controller
{
    private readonly IStudentPortalService _studentPortalService;
    private readonly UserManager<AppUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<StudentPortalController> _logger;

    public StudentPortalController(IStudentPortalService studentPortalService, UserManager<AppUser> userManager,
        ApplicationDbContext context, ILogger<StudentPortalController> logger)
    {
        _studentPortalService = studentPortalService;
        _userManager = userManager;
        _context = context;
        _logger = logger;
    }

    private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> Profile()
    {
        var profile = await _studentPortalService.GetMyProfileAsync(GetUserId());
        if (profile == null) return NotFound("Student profile not found.");

        var appUser = await _userManager.FindByIdAsync(GetUserId());
        if (appUser != null)
        {
            profile.FullName = $"{appUser.FirstName} {appUser.LastName}";
            profile.Email = appUser.Email ?? "";
        }

        return View(profile);
    }

    public async Task<IActionResult> Registration(string? search, int page = 1)
    {
        var registration = await _studentPortalService.GetRegistrationPageAsync(GetUserId(), search, page, 10);
        return View(registration);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(Guid courseId, string? search, int page = 1)
    {
        var success = await ChangeRegistrationAsync(courseId, _studentPortalService.EnrollInCourseAsync);
        if (success) TempData["SuccessMessage"] = "Đăng ký học phần thành công!";
        else TempData["ErrorMessage"] = "Không thể đăng ký. Hãy kiểm tra học kỳ, môn tiên quyết và các học phần đã đăng ký.";
        
        return RedirectToAction(nameof(Registration), new { search, page });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Drop(Guid courseId, string? search, int page = 1)
    {
        var success = await ChangeRegistrationAsync(courseId, _studentPortalService.DropCourseAsync);
        if (success) TempData["SuccessMessage"] = "Hủy đăng ký học phần thành công!";
        else TempData["ErrorMessage"] = "Chỉ có thể hủy học phần đã đăng ký trong học kỳ hiện tại và chưa có điểm.";
        
        return RedirectToAction(nameof(Registration), new { search, page });
    }

    private async Task<bool> ChangeRegistrationAsync(Guid courseId, Func<string, Guid, Task<bool>> change)
    {
        // Keep the duplicate or grade check and the enrollment write in one transaction.
        try
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            if (!await change(GetUserId(), courseId)) return false;
            await transaction.CommitAsync();
            return true;
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            _logger.LogWarning(ex, "Could not change registration for course {CourseId}", courseId);
            return false;
        }
    }

    public async Task<IActionResult> MyGrades()
    {
        var grades = await _studentPortalService.GetMyGradesAsync(GetUserId());
        return View(grades);
    }
}
