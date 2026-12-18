using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Web.Controllers;

namespace SIMS.Tests;

public class FacultyGradeControllerTests
{
    private readonly Course _course = new();
    private readonly Mock<IFacultyService> _service = new();
    private readonly FacultyController _controller;
    private readonly List<CourseGradeUpdateDto> _updates = new() { new() { EnrollmentId = Guid.NewGuid() } };

    public FacultyGradeControllerTests()
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "lecturer") }))
        };
        _service.Setup(s => s.GetAssignedCoursesAsync("lecturer")).ReturnsAsync(new[] { _course });
        _controller = new FacultyController(_service.Object, null!, null!, null!)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
        };
    }

    [Fact]
    public async Task SaveGrades_RefusesUnassignedCourse()
    {
        _controller.ModelState.SetModelValue("updates[0].Grade", "", "");
        _controller.ModelState.MarkFieldValid("updates[0].Grade");
        Assert.IsType<ForbidResult>(await _controller.SaveGrades(Guid.NewGuid(), _updates));
        _service.Verify(s => s.UpdateGradesAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyCollection<CourseGradeUpdateDto>>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid")]
    public async Task SaveGrades_MissingOrMalformedFieldDoesNotClearScore(string? input)
    {
        if (input != null)
        {
            _controller.ModelState.SetModelValue("updates[0].Grade", input, input);
            _controller.ModelState.AddModelError("updates[0].Grade", "Invalid number");
        }

        await _controller.SaveGrades(_course.Id, _updates);

        Assert.NotNull(_controller.TempData["ErrorMessage"]);
        _service.Verify(s => s.UpdateGradesAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyCollection<CourseGradeUpdateDto>>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveGrades_ExplicitlyBlankFieldSubmitsNullAndReportsBatchResult(bool saved)
    {
        _controller.ModelState.SetModelValue("updates[0].Grade", "", "");
        _controller.ModelState.MarkFieldValid("updates[0].Grade");
        _service.Setup(s => s.UpdateGradesAsync(_course.Id, _updates)).ReturnsAsync(saved);

        await _controller.SaveGrades(_course.Id, _updates);

        _service.Verify(s => s.UpdateGradesAsync(_course.Id, _updates), Times.Once);
        Assert.Null(_updates.Single().Grade);
        Assert.NotNull(_controller.TempData[saved ? "SuccessMessage" : "ErrorMessage"]);
    }
}
