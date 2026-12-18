using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
[Route("Faculties")]
[Route("Departments")]
public class FacultiesController : Controller
{
    private readonly IFacultyManagementService _facultyService;
    private readonly ILogger<FacultiesController> _logger;

    public FacultiesController(
        IFacultyManagementService facultyService,
        ILogger<FacultiesController> logger)
    {
        _facultyService = facultyService;
        _logger = logger;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index([FromQuery] FacultyFilterParams filterParams)
    {
        filterParams ??= new FacultyFilterParams();
        ViewBag.FilterParams = filterParams;

        try
        {
            var pagedResult = await _facultyService.GetFacultiesAsync(filterParams);
            return View(pagedResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi xảy ra khi tải danh sách Khoa.");
            TempData["ErrorMessage"] = "Không thể tải danh sách Khoa từ máy chủ. Vui lòng kiểm tra lại kết nối.";
            return View(new PagedResult<FacultyDto>());
        }
    }

    [HttpGet("Details/{id}")]
    public async Task<IActionResult> Details(Guid id)
    {
        var detail = await _facultyService.GetFacultyByIdAsync(id);
        if (detail == null)
        {
            return NotFound(new { message = "Không tìm thấy thông tin khoa yêu cầu." });
        }

        return Json(detail);
    }

    [HttpGet("GetFaculty/{id}")]
    public async Task<IActionResult> GetFaculty(Guid id)
    {
        var detail = await _facultyService.GetFacultyByIdAsync(id);
        if (detail == null)
        {
            return NotFound(new { message = "Không tìm thấy khoa." });
        }

        return Json(new
        {
            id = detail.Id,
            code = detail.Code,
            name = detail.Name,
            description = detail.Description,
            isActive = detail.IsActive
        });
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateFacultyDto model)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["ErrorMessage"] = $"Dữ liệu không hợp lệ: {errors}";
            return RedirectToAction(nameof(Index));
        }

        var result = await _facultyService.CreateFacultyAsync(model);
        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UpdateFacultyDto model)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["ErrorMessage"] = $"Dữ liệu không hợp lệ: {errors}";
            return RedirectToAction(nameof(Index));
        }

        var result = await _facultyService.UpdateFacultyAsync(model);
        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet("CheckDelete/{id}")]
    public async Task<IActionResult> CheckDelete(Guid id)
    {
        var check = await _facultyService.CanDeleteFacultyAsync(id);
        return Json(new { canDelete = check.CanDelete, message = check.Message });
    }

    [HttpPost("Delete/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _facultyService.DeleteFacultyAsync(id);
        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
