using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class CoursesController : Controller
{
    private readonly ICourseService _courseService;
    private readonly ILogger<CoursesController> _logger;

    public CoursesController(ICourseService courseService, ILogger<CoursesController> logger)
    {
        _courseService = courseService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] CourseFilterParams filterParams)
    {
        filterParams ??= new CourseFilterParams();
        ViewBag.FilterParams = filterParams;
        ViewBag.FacultyList = await _courseService.GetFacultiesAsync();
        ViewBag.DepartmentList = await _courseService.GetDepartmentsAsync();

        try
        {
            ViewBag.Prerequisites = await _courseService.GetPrerequisitesAsync();
            var pagedResult = await _courseService.GetCoursesAsync(filterParams);
            return View(pagedResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load the Course Management list.");
            TempData["ErrorMessage"] = "Unable to load course list. Please try again.";
            return View(new PagedResult<CourseDto>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name");
        ViewBag.Faculties = new SelectList(await _courseService.GetFacultiesAsync(), "Id", "FacultyId");
        ViewBag.Prerequisites = new SelectList(await _courseService.GetPrerequisitesAsync(), "Id", "Title");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCourseDto model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
            ViewBag.Faculties = new SelectList(await _courseService.GetFacultiesAsync(), "Id", "FacultyId", model.AssignedFacultyId);
            ViewBag.Prerequisites = new SelectList(await _courseService.GetPrerequisitesAsync(), "Id", "Title", model.PrerequisiteCourseId);
            return View(model);
        }

        var success = await _courseService.CreateCourseAsync(model);
        if (success)
        {
            TempData["SuccessMessage"] = "Course created successfully.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, "Không thể tạo môn học. Hãy kiểm tra mã môn trùng, khoa, giảng viên và môn tiên quyết.");
        ViewBag.Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        ViewBag.Faculties = new SelectList(await _courseService.GetFacultiesAsync(), "Id", "FacultyId", model.AssignedFacultyId);
        ViewBag.Prerequisites = new SelectList(await _courseService.GetPrerequisitesAsync(), "Id", "Title", model.PrerequisiteCourseId);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var course = await _courseService.GetCourseByIdAsync(id);
        if (course == null) return NotFound();

        var model = new UpdateCourseDto
        {
            Id = course.Id,
            Title = course.Title,
            Description = course.Description,
            Credits = course.Credits,
            DepartmentId = course.DepartmentId,
            AssignedFacultyId = course.AssignedFacultyId,
            PrerequisiteCourseId = course.PrerequisiteCourseId
        };

        ViewBag.Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        ViewBag.Faculties = new SelectList(await _courseService.GetFacultiesAsync(), "Id", "FacultyId", model.AssignedFacultyId);
        ViewBag.Prerequisites = new SelectList(await _courseService.GetPrerequisitesAsync(model.Id), "Id", "Title", model.PrerequisiteCourseId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateCourseDto model)
    {
        if (id != model.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
            ViewBag.Faculties = new SelectList(await _courseService.GetFacultiesAsync(), "Id", "FacultyId", model.AssignedFacultyId);
            ViewBag.Prerequisites = new SelectList(await _courseService.GetPrerequisitesAsync(model.Id), "Id", "Title", model.PrerequisiteCourseId);
            return View(model);
        }

        var success = await _courseService.UpdateCourseAsync(model);
        if (success)
        {
            TempData["SuccessMessage"] = "Course updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, "Không thể cập nhật. Hãy kiểm tra khoa, giảng viên và bảo đảm các môn tiên quyết không tạo thành vòng lặp.");
        ViewBag.Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        ViewBag.Faculties = new SelectList(await _courseService.GetFacultiesAsync(), "Id", "FacultyId", model.AssignedFacultyId);
        ViewBag.Prerequisites = new SelectList(await _courseService.GetPrerequisitesAsync(model.Id), "Id", "Title", model.PrerequisiteCourseId);
        return View(model);
    }

    [HttpPost("[controller]/Delete/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var success = await _courseService.DeleteCourseAsync(id);
        if (success)
        {
            TempData["SuccessMessage"] = "Course has been archived successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = "This course cannot be deleted because it has active enrollment history or related records.";
        }

        return RedirectToAction(nameof(Index));
    }
}
