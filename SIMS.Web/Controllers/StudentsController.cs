using System.Data;
using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class StudentsController : Controller
{
    private readonly IStudentService _studentService;
    private readonly UserManager<AppUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<StudentsController> _logger;

    public StudentsController(IStudentService studentService, UserManager<AppUser> userManager,
        ApplicationDbContext context, ILogger<StudentsController> logger)
    {
        _studentService = studentService;
        _userManager = userManager;
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var students = await _context.Students
            .Where(s => !s.IsDeleted)
            .OrderBy(s => s.StudentId)
            .Select(s => new StudentDto
            {
                Id = s.Id,
                UserId = s.UserId,
                StudentId = s.StudentId,
                FirstName = s.User != null ? s.User.FirstName : "",
                LastName = s.User != null ? s.User.LastName : "",
                Email = s.User != null ? (s.User.Email ?? "") : "",
                DateOfBirth = s.DateOfBirth,
                Address = s.Address,
                DepartmentId = s.DepartmentId,
                DepartmentName = s.Department != null ? s.Department.Name : "N/A"
            })
            .ToListAsync();

        return View(students);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadDepartmentsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateStudentDto model, [FromForm] string? initialPassword)
    {
        if (string.IsNullOrWhiteSpace(initialPassword))
        {
            ModelState.AddModelError(nameof(initialPassword), "Vui lòng nhập mật khẩu ban đầu.");
        }

        if (ModelState.IsValid && await SaveStudentChangeAsync(async () =>
        {
            if (!await ValidateProfileAsync(model.DepartmentId, model.DateOfBirth)) return false;

            model.StudentId = model.StudentId.Trim().ToUpperInvariant();
            if (await _context.Students.IgnoreQueryFilters().AnyAsync(s => s.StudentId.Trim().ToUpper() == model.StudentId))
            {
                ModelState.AddModelError(nameof(model.StudentId), "Mã sinh viên này đã được sử dụng.");
                return false;
            }

            var email = $"{model.StudentId.ToLowerInvariant()}@sims.com";
            var user = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim()
            };

            if (!CheckIdentityResult(await _userManager.CreateAsync(user, initialPassword!)) ||
                !CheckIdentityResult(await _userManager.AddToRoleAsync(user, "Student"))) return false;

            model.UserId = user.Id;
            return await _studentService.CreateStudentAsync(model);
        }))
        {
            TempData["SuccessMessage"] = $"Đã tạo sinh viên và tài khoản {model.StudentId.ToLowerInvariant()}@sims.com.";
            return RedirectToAction(nameof(Index));
        }

        await LoadDepartmentsAsync(model.DepartmentId);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var student = await _studentService.GetStudentByIdAsync(id);
        if (student == null) return NotFound();

        var user = await FindStudentAccountAsync(student);
        if (user == null) return RedirectWithError();

        var model = new UpdateStudentDto
        {
            Id = student.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            DateOfBirth = student.DateOfBirth,
            Address = student.Address,
            DepartmentId = student.DepartmentId
        };

        await LoadDepartmentsAsync(model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] Guid id, UpdateStudentDto model)
    {
        if (id != model.Id || id == Guid.Empty) return NotFound();

        if (ModelState.IsValid && await SaveStudentChangeAsync(async () =>
        {
            if (!await ValidateProfileAsync(model.DepartmentId, model.DateOfBirth)) return false;

            var student = await _studentService.GetStudentByIdAsync(id);
            var user = await FindStudentAccountAsync(student);
            if (user == null) return false;

            user.FirstName = model.FirstName.Trim();
            user.LastName = model.LastName.Trim();
            return CheckIdentityResult(await _userManager.UpdateAsync(user)) &&
                   await _studentService.UpdateStudentAsync(model);
        }))
        {
            TempData["SuccessMessage"] = "Đã cập nhật thông tin sinh viên.";
            return RedirectToAction(nameof(Index));
        }

        await LoadDepartmentsAsync(model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await SaveStudentChangeAsync(async () =>
        {
            var student = await _studentService.GetStudentByIdAsync(id);
            var user = await FindStudentAccountAsync(student);
            if (user == null) return false;

            if (!await _studentService.DeleteStudentAsync(id))
            {
                ModelState.AddModelError("", "Không thể xóa sinh viên có lịch sử đăng ký môn hoặc kết quả học tập.");
                return false;
            }

            return CheckIdentityResult(await _userManager.DeleteAsync(user));
        });

        if (!deleted) return RedirectWithError();
        TempData["SuccessMessage"] = "Đã xóa sinh viên và tài khoản đăng nhập.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadDepartmentsAsync(Guid? selectedId = null)
    {
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", selectedId);
    }

    private async Task<bool> ValidateProfileAsync(Guid departmentId, DateTime dateOfBirth)
    {
        if (dateOfBirth == default || dateOfBirth.Date >= DateTime.Today)
        {
            ModelState.AddModelError(nameof(StudentDto.DateOfBirth), "Ngày sinh phải trước ngày hôm nay.");
        }
        if (!await _context.Departments.AnyAsync(d => d.Id == departmentId && !d.IsDeleted))
        {
            ModelState.AddModelError(nameof(StudentDto.DepartmentId), "Vui lòng chọn một khoa đang hoạt động.");
        }
        return ModelState.IsValid;
    }

    private async Task<AppUser?> FindStudentAccountAsync(StudentDto? student)
    {
        if (student == null || string.IsNullOrWhiteSpace(student.UserId) ||
            await _userManager.FindByIdAsync(student.UserId) is not { } user)
        {
            ModelState.AddModelError("", "Không tìm thấy hồ sơ hoặc tài khoản của sinh viên.");
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Count != 1 || !roles.Contains("Student") ||
            await _context.Students.IgnoreQueryFilters().AnyAsync(s => s.UserId == user.Id && s.Id != student.Id) ||
            await _context.Faculties.IgnoreQueryFilters().AnyAsync(f => f.UserId == user.Id))
        {
            ModelState.AddModelError("", "Tài khoản này không thuộc riêng một sinh viên. Vui lòng kiểm tra lại liên kết tài khoản.");
            return null;
        }
        return user;
    }

    private bool CheckIdentityResult(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }
        return result.Succeeded;
    }

    private async Task<bool> SaveStudentChangeAsync(Func<Task<bool>> change)
    {
        try
        {
            // Identity and the student repository save independently on the same scoped context.
            await using var transaction = _context.Database.IsRelational()
                ? await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable)
                : null;

            if (await change())
            {
                if (transaction != null) await transaction.CommitAsync();
                return true;
            }
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException)
        {
            _logger.LogError(ex, "Failed to save the student profile and account.");
        }

        if (ModelState.IsValid)
        {
            ModelState.AddModelError("", "Không thể lưu thay đổi. Vui lòng kiểm tra dữ liệu và thử lại.");
        }
        return false;
    }

    private IActionResult RedirectWithError()
    {
        TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
            ?? "Không thể thực hiện thao tác với sinh viên này.";
        return RedirectToAction(nameof(Index));
    }
}
