using Microsoft.EntityFrameworkCore;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;
using SIMS.Persistence.Repositories;

namespace SIMS.Tests;

public class CourseManagementTests : IDisposable
{
    private readonly ApplicationDbContext _db = new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly Department _department = new() { Code = "SE", Name = "Software Engineering" };
    private readonly CourseService _service;

    public CourseManagementTests()
    {
        _service = new CourseService(new UnitOfWork(_db));
        _db.Departments.Add(_department);
        _db.SaveChanges();
    }

    [Fact]
    public async Task Prerequisites_CannotMakeCycleOrArchiveRequiredCourse()
    {
        var intro = new Course { Code = "SE1", Department = _department, Title = "Intro", Credits = 2 };
        var next = new Course { Code = "SE2", Department = _department, PrerequisiteCourse = intro };
        var advanced = new Course { Code = "SE3", Department = _department, PrerequisiteCourse = next };
        _db.AddRange(intro, next, advanced);
        await _db.SaveChangesAsync();
        var update = new UpdateCourseDto
        {
            Id = intro.Id, Title = "New title", Credits = 3, DepartmentId = _department.Id
        };

        foreach (var invalid in new[] { intro.Id, advanced.Id, Guid.NewGuid() })
        {
            update.PrerequisiteCourseId = invalid;
            Assert.False(await _service.UpdateCourseAsync(update));
        }
        Assert.False(await _service.DeleteCourseAsync(intro.Id));
        Assert.Equal("Intro", intro.Title);
        Assert.False(intro.IsDeleted);
        Assert.Null(intro.PrerequisiteCourseId);
    }

    [Fact]
    public async Task Create_RejectsInactiveDepartmentAndInvalidCredits()
    {
        var input = new CreateCourseDto { Code = "SE1", Title = "Intro", DepartmentId = _department.Id, Credits = 11 };
        Assert.False(await _service.CreateCourseAsync(input));
        input.Credits = 3;
        _department.IsDeleted = true;
        await _db.SaveChangesAsync();
        Assert.False(await _service.CreateCourseAsync(input));
        Assert.Empty(_db.Courses);
    }

    [Fact]
    public async Task ArchivedCourse_AppearsOnlyInAdministrativeLists()
    {
        var course = new Course { Code = "SE1", Title = "Intro", Department = _department };
        _db.Courses.Add(course);
        await _db.SaveChangesAsync();
        Assert.True(await _service.DeleteCourseAsync(course.Id));
        _db.ChangeTracker.Clear();

        var result = await _service.GetCoursesAsync(new CourseFilterParams { Status = "inactive" });
        Assert.False(Assert.Single(result.Items).IsActive);
        Assert.Equal(1, result.InactiveCoursesCount);
        Assert.Empty(await _service.GetPrerequisitesAsync());
        Assert.Empty(await _service.GetAllCoursesAsync());
        Assert.Null(await _service.GetCourseByIdAsync(course.Id));
    }

    [Fact]
    public async Task SemesterFilter_CountsOnlyDistinctStudentsWithVisibleEnrollmentsInThatTerm()
    {
        var course = new Course { Code = "SE1", Title = "Intro", Department = _department };
        var current = new Semester { Name = "Current" };
        var previous = new Semester { Name = "Previous" };
        var first = new Student { StudentId = "001", Department = _department };
        var second = new Student { StudentId = "002", Department = _department };
        _db.AddRange(
            new Enrollment { Student = first, Semester = current, Course = course },
            new Enrollment { Student = second, Semester = current, Course = course, IsDeleted = true },
            new Enrollment { Student = second, Semester = previous, Course = course },
            new Enrollment { Student = first, Semester = previous, Course = course });
        await _db.SaveChangesAsync();

        var result = await _service.GetCoursesAsync(new CourseFilterParams { SemesterId = current.Id });
        Assert.Equal(1, Assert.Single(result.Items).StudentCount);
        Assert.Equal(2, Assert.Single(await _service.GetAllCoursesAsync()).StudentCount);
    }

    public void Dispose() => _db.Dispose();
}
