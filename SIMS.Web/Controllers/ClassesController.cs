using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class ClassesController : Controller
{
    private readonly ICourseService _courseService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ClassesController> _logger;

    public ClassesController(ICourseService courseService, IUnitOfWork unitOfWork, ILogger<ClassesController> logger)
    {
        _courseService = courseService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] CourseFilterParams filterParams)
    {
        filterParams ??= new CourseFilterParams();
        ViewBag.FilterParams = filterParams;
        ViewBag.FacultyList = await _courseService.GetFacultiesAsync();
        ViewBag.DepartmentList = await _courseService.GetDepartmentsAsync();
        ViewBag.SemesterList = (await _unitOfWork.Repository<Semester>().GetAllAsync())
            .Where(s => !s.IsDeleted)
            .OrderByDescending(s => s.StartDate)
            .ToList();

        try
        {
            var result = await _courseService.GetCoursesAsync(filterParams);
            return View(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load class management data.");
            TempData["ErrorMessage"] = "Unable to load class data. Please try again.";
            return View(new PagedResult<CourseDto>());
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCourseDto model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please complete all required class fields before saving.";
            return RedirectToAction(nameof(Index));
        }

        var success = await _courseService.CreateCourseAsync(model);
        if (success)
        {
            TempData["SuccessMessage"] = "Class created successfully.";
            return RedirectToAction(nameof(Index));
        }

        TempData["ErrorMessage"] = "A class with this code already exists or the selected data is invalid.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UpdateCourseDto model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please correct the invalid class details and try again.";
            return RedirectToAction(nameof(Index));
        }

        var success = await _courseService.UpdateCourseAsync(model);
        if (success)
        {
            TempData["SuccessMessage"] = "Class updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        TempData["ErrorMessage"] = "The selected class could not be updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("[controller]/Delete/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var success = await _courseService.DeleteCourseAsync(id);
        if (success)
        {
            TempData["SuccessMessage"] = "Class archived successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = "The class cannot be removed because student records or enrollment history depend on it.";
        }

        return RedirectToAction(nameof(Index));
    }
}
