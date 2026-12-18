using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;
using SIMS.Persistence.Repositories;

namespace SIMS.Tests;

public class ServiceIntegrationTests
{
    [Fact]
    public async Task StudentService_CreatesReadsUpdatesAndDeletesStudent()
    {
        using var database = new TestDatabase();
        var department = new Department { Code = "SE", Name = "Software Engineering" };
        await database.Context.Departments.AddAsync(department);
        await database.Context.SaveChangesAsync();
        using var unitOfWork = new UnitOfWork(database.Context);
        var service = new StudentService(unitOfWork);

        var created = await service.CreateStudentAsync(new CreateStudentDto
        {
            UserId = "student-user",
            StudentId = "SE001",
            DateOfBirth = new DateTime(2000, 1, 1),
            Address = "Old address",
            DepartmentId = department.Id
        });
        created.Should().BeTrue();
        var student = (await service.GetAllStudentsAsync()).Single();
        student.DepartmentName.Should().Be("Software Engineering");

        (await service.UpdateStudentAsync(new UpdateStudentDto
        {
            Id = student.Id,
            DateOfBirth = student.DateOfBirth,
            Address = "New address",
            DepartmentId = department.Id
        })).Should().BeTrue();
        (await service.GetStudentByIdAsync(student.Id))!.Address.Should().Be("New address");
        (await service.DeleteStudentAsync(student.Id)).Should().BeTrue();
        (await service.GetAllStudentsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task CourseService_ValidatesCreatesAndSoftDeletesCourse()
    {
        using var database = new TestDatabase();
        var department = new Department { Code = "SE", Name = "Software Engineering" };
        await database.Context.Departments.AddAsync(department);
        await database.Context.SaveChangesAsync();
        using var unitOfWork = new UnitOfWork(database.Context);
        var service = new CourseService(unitOfWork);
        var dto = new CreateCourseDto { Code = "CS101", Title = "Programming", Credits = 3, DepartmentId = department.Id };

        (await service.CreateCourseAsync(dto)).Should().BeTrue();
        (await service.CreateCourseAsync(dto)).Should().BeFalse();
        var createdCourse = (await service.GetAllCoursesAsync()).Single();
        createdCourse.DepartmentName.Should().Be(department.Name);
        (await service.DeleteCourseAsync(createdCourse.Id)).Should().BeTrue();
        (await service.GetCourseByIdAsync(createdCourse.Id)).Should().BeNull();
    }

    [Fact]
    public async Task FacultyManagementService_CreatesUpdatesAndSoftDeletesDepartment()
    {
        using var database = new TestDatabase();
        using var unitOfWork = new UnitOfWork(database.Context);
        var service = new FacultyManagementService(unitOfWork);

        var created = await service.CreateFacultyAsync(new CreateFacultyDto { Code = " ai ", Name = " Artificial Intelligence ", IsActive = true });
        created.Success.Should().BeTrue();
        var departmentId = created.Id!.Value;
        (await service.GetFacultyByIdAsync(departmentId))!.Code.Should().Be("AI");

        (await service.UpdateFacultyAsync(new UpdateFacultyDto { Id = departmentId, Code = "AI", Name = "AI Department", IsActive = true })).Success.Should().BeTrue();
        (await service.CanDeleteFacultyAsync(departmentId)).CanDelete.Should().BeTrue();
        (await service.DeleteFacultyAsync(departmentId)).Success.Should().BeTrue();
        (await database.Context.Departments.IgnoreQueryFilters().SingleAsync(d => d.Id == departmentId)).IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task AdminDashboardService_AggregatesPersistedRecords()
    {
        using var database = new TestDatabase();
        var department = new Department { Code = "SE", Name = "Software Engineering" };
        var student = new Student { UserId = "student-user", StudentId = "SE001", Department = department };
        var faculty = new Faculty { UserId = "faculty-user", FacultyId = "F001", Department = department };
        var semester = new Semester { Name = "Fall 2026", IsActive = true };
        var course = new Course { Code = "CS101", Title = "Programming", Credits = 3, Department = department };
        var enrollment = new Enrollment { Student = student, Course = course, Semester = semester, EnrollmentDate = DateTime.UtcNow, Grade = 87 };
        await database.Context.AddRangeAsync(department, student, faculty, semester, course, enrollment);
        await database.Context.SaveChangesAsync();
        using var unitOfWork = new UnitOfWork(database.Context);

        var result = await new AdminDashboardService(unitOfWork).GetDashboardDataAsync();

        result.TotalStudents.Should().Be(1);
        result.TotalLecturers.Should().Be(1);
        result.TotalFaculties.Should().Be(1);
        result.TotalCourses.Should().Be(1);
        result.TotalEnrollments.Should().Be(1);
        result.AverageGrade.Should().Be(87);
        result.ActiveSemesterName.Should().Be("Fall 2026");
    }

    [Fact]
    public async Task StudentPortalService_EnrollsDropsAndReturnsGrades()
    {
        using var database = new TestDatabase();
        var department = new Department { Code = "SE", Name = "Software Engineering" };
        var student = new Student { UserId = "student-user", StudentId = "SE001", Department = department };
        var semester = new Semester { Name = "Fall 2026", IsActive = true };
        var course = new Course { Code = "CS101", Title = "Programming", Credits = 3, Department = department };
        var enrollment = new Enrollment { Student = student, Course = course, Semester = semester, EnrollmentDate = DateTime.UtcNow, Grade = 0 };
        await database.Context.AddRangeAsync(department, student, semester, course, enrollment);
        await database.Context.SaveChangesAsync();
        using var unitOfWork = new UnitOfWork(database.Context);
        var service = new StudentPortalService(unitOfWork);

        var profile = await service.GetMyProfileAsync(student.UserId);
        profile!.DepartmentName.Should().Be(department.Name);
        (await service.GetMyGradesAsync(student.UserId)).Single().Grade.Should().Be(0);
        (await service.EnrollInCourseAsync(student.UserId, course.Id)).Should().BeFalse();
        (await service.DropCourseAsync(student.UserId, course.Id)).Should().BeFalse();
        (await service.GetRegistrationPageAsync(student.UserId, null, 1, 10)).RegisteredCourses.Single().HasGrade.Should().BeTrue();
        (await database.Context.Enrollments.SingleAsync()).Grade.Should().Be(0);

        enrollment.Grade = null;
        await database.Context.SaveChangesAsync();
        (await service.DropCourseAsync(student.UserId, course.Id)).Should().BeTrue();
        (await service.EnrollInCourseAsync(student.UserId, course.Id)).Should().BeTrue();
        (await service.GetAvailableCoursesAsync(student.UserId)).Single().IsEnrolled.Should().BeTrue();
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(4.9, false)]
    [InlineData(5.0, true)]
    [InlineData(10.0, true)]
    public async Task StudentPortalService_ChecksStudentsOwnPrerequisiteForDisplayAndEnrollment(double? grade, bool eligible)
    {
        using var database = new TestDatabase();
        var student = new Student { UserId = "student-user" };
        var other = new Student { UserId = "other-user" };
        var past = new Semester { Name = "Spring" };
        var current = new Semester { Name = "Fall", IsActive = true };
        var prerequisite = new Course { Code = "CS101" };
        var next = new Course { Code = "CS102", PrerequisiteCourse = prerequisite };
        await database.Context.AddRangeAsync(current, next,
            new Enrollment { Student = student, Course = prerequisite, Semester = past, Grade = grade },
            new Enrollment { Student = other, Course = prerequisite, Semester = past, Grade = 10 },
            new Enrollment { Student = student, Course = prerequisite, Semester = past, Grade = 10, IsDeleted = true });
        await database.Context.SaveChangesAsync();
        using var unitOfWork = new UnitOfWork(database.Context);
        var service = new StudentPortalService(unitOfWork);

        var page = await service.GetRegistrationPageAsync(student.UserId, "CS102", 1, 10);
        page.Courses.Single().MissingPrerequisite.Should().Be(eligible ? null : prerequisite.Code);
        (await service.EnrollInCourseAsync(student.UserId, next.Id)).Should().Be(eligible);
        (await database.Context.Enrollments.AnyAsync(e => e.CourseId == next.Id &&
            e.StudentId == student.Id && e.SemesterId == current.Id)).Should().Be(eligible);
    }

    [Fact]
    public async Task FacultyService_ListsAssignedClassesAndPersistsGradeChanges()
    {
        using var database = new TestDatabase();
        var department = new Department { Code = "SE", Name = "Software Engineering" };
        var faculty = new Faculty { UserId = "faculty-user", FacultyId = "F001", Department = department };
        var semester = new Semester { Name = "Fall 2026", IsActive = true };
        var student = new Student { UserId = "student-user", StudentId = "SE001", Department = department };
        var course = new Course { Code = "CS101", Title = "Programming", Department = department, AssignedFaculty = faculty };
        var enrollment = new Enrollment { Student = student, Course = course, Semester = semester, EnrollmentDate = DateTime.UtcNow, Grade = 7 };
        await database.Context.AddRangeAsync(department, faculty, semester, student, course, enrollment);
        await database.Context.SaveChangesAsync();
        using var unitOfWork = new UnitOfWork(database.Context);
        var service = new FacultyService(unitOfWork);

        (await service.GetAssignedCoursesAsync(faculty.UserId)).Should().ContainSingle().Which.Code.Should().Be("CS101");
        var classes = await service.GetMyClassesAsync(faculty.UserId);
        classes.Items.Should().ContainSingle().Which.StudentCount.Should().Be(1);
        var grades = (await service.GetCourseGradesAsync(course.Id)).ToList();
        grades.Should().ContainSingle().Which.Grade.Should().Be(7);
        grades.Single().SemesterName.Should().Be(semester.Name);

        foreach (var grade in new double?[] { 9.5, 10, 0, null })
        {
            var saved = await service.UpdateGradesAsync(course.Id,
                new[] { new CourseGradeUpdateDto { EnrollmentId = enrollment.Id, Grade = grade } });
            saved.Should().BeTrue();
            database.Context.ChangeTracker.Clear();
            (await service.GetCourseGradesAsync(course.Id)).Single().Grade.Should().Be(grade);
        }
    }

    private sealed class TestDatabase : IDisposable
    {
        public ApplicationDbContext Context { get; }

        public TestDatabase()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"SIMS-tests-{Guid.NewGuid()}")
                .Options;
            Context = new ApplicationDbContext(options);
            Context.Database.EnsureCreated();
        }

        public void Dispose() => Context.Dispose();
    }
}
