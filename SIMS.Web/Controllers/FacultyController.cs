using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;
using SIMS.Web.Models;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Faculty")]
public class FacultyController : Controller
{
    private readonly IFacultyService _facultyService;
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly ApplicationDbContext _context;

    public FacultyController(
        IFacultyService facultyService,
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        ApplicationDbContext context)
    {
        _facultyService = facultyService;
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        var faculty = await _context.Faculties
            .Include(f => f.Department)
            .SingleOrDefaultAsync(f => f.UserId == userId);

        if (user == null || faculty == null) return NotFound("Không tìm thấy hồ sơ giảng viên.");

        return View(new LecturerProfileViewModel
        {
            FacultyId = faculty.FacultyId,
            Title = faculty.Title,
            DepartmentName = faculty.Department?.Name ?? "Chưa cập nhật",
            HireDate = faculty.HireDate,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(LecturerProfileViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        var faculty = await _context.Faculties
            .Include(f => f.Department)
            .SingleOrDefaultAsync(f => f.UserId == userId);

        if (user == null || faculty == null) return NotFound("Không tìm thấy hồ sơ giảng viên.");

        if (!ModelState.IsValid)
        {
            PopulateProfileReadOnlyFields(model, faculty, user);
            return View(model);
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber)
            ? null
            : model.PhoneNumber.Trim();

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            PopulateProfileReadOnlyFields(model, faculty, user);
            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["SuccessMessage"] = "Hồ sơ giảng viên đã được cập nhật.";
        return RedirectToAction(nameof(Profile));
    }

    private static void PopulateProfileReadOnlyFields(
        LecturerProfileViewModel model,
        Faculty faculty,
        AppUser user)
    {
        model.FacultyId = faculty.FacultyId;
        model.Title = faculty.Title;
        model.DepartmentName = faculty.Department?.Name ?? "Chưa cập nhật";
        model.HireDate = faculty.HireDate;
        model.Email = user.Email ?? string.Empty;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var dashboard = await _facultyService.GetDashboardDataAsync(userId);
        return View(dashboard);
    }

    [HttpGet]
    public async Task<IActionResult> Classes([FromQuery] LecturerClassFilterParams filter)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        filter ??= new LecturerClassFilterParams();
        var result = await _facultyService.GetMyClassesAsync(userId, filter);

        var courses = await _facultyService.GetAssignedCoursesAsync(userId);
        ViewBag.CourseList = courses.OrderBy(c => c.Code).ToList();
        ViewBag.FilterParams = filter;
        ViewBag.SemesterList = (await _facultyService.GetMyClassesAsync(userId, new LecturerClassFilterParams { PageSize = int.MaxValue }))
            .Items
            .Select(c => new { c.SemesterName, c.SemesterId })
            .Distinct()
            .Where(x => x.SemesterId.HasValue)
            .Select(x => new Semester { Id = x.SemesterId!.Value, Name = x.SemesterName })
            .OrderByDescending(s => s.Name)
            .ToList();

        return View(result);
    }

    [HttpGet]
    public async Task<IActionResult> ClassDetails(Guid id, string? searchTerm = null, string? status = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var detail = await _facultyService.GetMyClassDetailAsync(userId, id);
        if (detail == null)
        {
            return Forbid();
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            detail.SearchTerm = searchTerm.Trim();
            detail.Students = detail.Students
                .Where(s => s.StudentCode.Contains(detail.SearchTerm, StringComparison.OrdinalIgnoreCase)
                    || s.StudentName.Contains(detail.SearchTerm, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "all", StringComparison.OrdinalIgnoreCase))
        {
            detail.StatusFilter = status;
            detail.Students = detail.Students
                .Where(s => s.Status.Equals(status, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return View(detail);
    }

    public async Task<IActionResult> CourseGrades(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var assignedCourses = await _facultyService.GetAssignedCoursesAsync(userId);
        if (assignedCourses.All(c => c.Id != id))
        {
            return Forbid();
        }

        var course = await _facultyService.GetCourseByIdAsync(id);
        if (course == null) return NotFound();

        var grades = await _facultyService.GetCourseGradesAsync(id);

        ViewBag.CourseTitle = course.Title;
        ViewBag.CourseCode = course.Code;
        ViewBag.CourseId = course.Id;

        return View(grades);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveGrades([FromForm] Guid courseId, [FromForm] List<CourseGradeUpdateDto> updates)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var assignedCourses = await _facultyService.GetAssignedCoursesAsync(userId);
        if (assignedCourses.All(c => c.Id != courseId))
        {
            return Forbid();
        }

        // An explicitly empty grade clears the score. A missing field means the form is incomplete.
        try
        {
            if (ModelState.IsValid && updates.Count > 0 &&
                Enumerable.Range(0, updates.Count).All(i => ModelState.ContainsKey($"updates[{i}].Grade")) &&
                await _facultyService.UpdateGradesAsync(courseId, updates))
            {
                TempData["SuccessMessage"] = "Đã lưu bảng điểm.";
            }
            else
            {
                TempData["ErrorMessage"] = "Chưa lưu bảng điểm. Hãy kiểm tra danh sách sinh viên và nhập điểm từ 0 đến 10.";
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] = "Danh sách đăng ký đã thay đổi. Vui lòng kiểm tra lại bảng điểm trước khi lưu.";
        }

        return RedirectToAction(nameof(CourseGrades), new { id = courseId });
    }
}
