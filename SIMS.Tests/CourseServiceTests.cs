using FluentAssertions;
using Moq;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using Xunit;

namespace SIMS.Tests;

public class CourseServiceTests
{
    [Fact]
    public async Task GetCoursesAsync_WithEmptyDatabase_ReturnsZeroStats()
    {
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var mockCourseRepo = new Mock<IGenericRepository<Course>>();
        mockCourseRepo.Setup(r => r.GetAllIncludingDeletedAsync()).ReturnsAsync(new List<Course>());
        mockUnitOfWork.Setup(u => u.Repository<Course>()).Returns(mockCourseRepo.Object);

        var mockDepartmentRepo = new Mock<IGenericRepository<Department>>();
        mockDepartmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Department>());
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDepartmentRepo.Object);

        var mockFacultyRepo = new Mock<IGenericRepository<Faculty>>();
        mockFacultyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Faculty>());
        mockUnitOfWork.Setup(u => u.Repository<Faculty>()).Returns(mockFacultyRepo.Object);

        var mockEnrollmentRepo = new Mock<IGenericRepository<Enrollment>>();
        mockEnrollmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Enrollment>());
        mockUnitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(mockEnrollmentRepo.Object);

        var mockUserRepo = new Mock<IGenericRepository<AppUser>>();
        mockUserRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppUser>());
        mockUnitOfWork.Setup(u => u.Repository<AppUser>()).Returns(mockUserRepo.Object);

        var service = new CourseService(mockUnitOfWork.Object);

        var result = await service.GetCoursesAsync(new CourseFilterParams());

        result.TotalItems.Should().Be(0);
        result.TotalCoursesCount.Should().Be(0);
        result.ActiveCoursesCount.Should().Be(0);
        result.InactiveCoursesCount.Should().Be(0);
        result.TotalCredits.Should().Be(0);
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCoursesAsync_WithFilters_ReturnsMatchingCourses()
    {
        var department = new Department { Id = Guid.NewGuid(), Code = "SE", Name = "Software Engineering" };
        var faculty = new Faculty { Id = Guid.NewGuid(), FacultyId = "F-100", DepartmentId = department.Id, Title = "Dr." };
        var activeCourse = new Course { Id = Guid.NewGuid(), Code = "PRN211", Title = "C# .NET", Credits = 3, DepartmentId = department.Id, AssignedFacultyId = faculty.Id, IsDeleted = false };
        var inactiveCourse = new Course { Id = Guid.NewGuid(), Code = "DBI202", Title = "Database", Credits = 4, DepartmentId = department.Id, AssignedFacultyId = faculty.Id, IsDeleted = true };

        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var mockCourseRepo = new Mock<IGenericRepository<Course>>();
        mockCourseRepo.Setup(r => r.GetAllIncludingDeletedAsync()).ReturnsAsync(new List<Course> { activeCourse, inactiveCourse });
        mockUnitOfWork.Setup(u => u.Repository<Course>()).Returns(mockCourseRepo.Object);

        var mockDepartmentRepo = new Mock<IGenericRepository<Department>>();
        mockDepartmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Department> { department });
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDepartmentRepo.Object);

        var mockFacultyRepo = new Mock<IGenericRepository<Faculty>>();
        mockFacultyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Faculty> { faculty });
        mockUnitOfWork.Setup(u => u.Repository<Faculty>()).Returns(mockFacultyRepo.Object);

        var mockEnrollmentRepo = new Mock<IGenericRepository<Enrollment>>();
        mockEnrollmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Enrollment>());
        mockUnitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(mockEnrollmentRepo.Object);

        var mockUserRepo = new Mock<IGenericRepository<AppUser>>();
        mockUserRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppUser>());
        mockUnitOfWork.Setup(u => u.Repository<AppUser>()).Returns(mockUserRepo.Object);

        var service = new CourseService(mockUnitOfWork.Object);

        var result = await service.GetCoursesAsync(new CourseFilterParams
        {
            SearchTerm = "PRN",
            Status = "active",
            Page = 1,
            PageSize = 10
        });

        result.TotalItems.Should().Be(1);
        result.Items.Should().ContainSingle(item => item.Code == "PRN211");
        result.TotalCoursesCount.Should().Be(2);
        result.ActiveCoursesCount.Should().Be(1);
        result.InactiveCoursesCount.Should().Be(1);
        result.TotalCredits.Should().Be(7);
    }

    [Fact]
    public async Task GetCoursesAsync_WithSemesterFilter_ReturnsMatchingCourseSet()
    {
        var department = new Department { Id = Guid.NewGuid(), Code = "SE", Name = "Software Engineering" };
        var faculty = new Faculty { Id = Guid.NewGuid(), FacultyId = "F-100", DepartmentId = department.Id, Title = "Dr." };
        var semester = new Semester { Id = Guid.NewGuid(), Name = "Fall 2026", IsActive = true };
        var courseA = new Course { Id = Guid.NewGuid(), Code = "PRN211", Title = "C# .NET", Credits = 3, DepartmentId = department.Id, AssignedFacultyId = faculty.Id, IsDeleted = false };
        var courseB = new Course { Id = Guid.NewGuid(), Code = "DBI202", Title = "Database", Credits = 4, DepartmentId = department.Id, AssignedFacultyId = faculty.Id, IsDeleted = false };

        var enrollment = new Enrollment { Id = Guid.NewGuid(), CourseId = courseA.Id, SemesterId = semester.Id, StudentId = Guid.NewGuid(), EnrollmentDate = DateTime.UtcNow, IsDeleted = false };

        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var mockCourseRepo = new Mock<IGenericRepository<Course>>();
        mockCourseRepo.Setup(r => r.GetAllIncludingDeletedAsync()).ReturnsAsync(new List<Course> { courseA, courseB });
        mockUnitOfWork.Setup(u => u.Repository<Course>()).Returns(mockCourseRepo.Object);

        var mockDepartmentRepo = new Mock<IGenericRepository<Department>>();
        mockDepartmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Department> { department });
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDepartmentRepo.Object);

        var mockFacultyRepo = new Mock<IGenericRepository<Faculty>>();
        mockFacultyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Faculty> { faculty });
        mockUnitOfWork.Setup(u => u.Repository<Faculty>()).Returns(mockFacultyRepo.Object);

        var mockEnrollmentRepo = new Mock<IGenericRepository<Enrollment>>();
        mockEnrollmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Enrollment> { enrollment });
        mockUnitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(mockEnrollmentRepo.Object);

        var mockUserRepo = new Mock<IGenericRepository<AppUser>>();
        mockUserRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppUser>());
        mockUnitOfWork.Setup(u => u.Repository<AppUser>()).Returns(mockUserRepo.Object);

        var service = new CourseService(mockUnitOfWork.Object);
        var result = await service.GetCoursesAsync(new CourseFilterParams { SemesterId = semester.Id, Page = 1, PageSize = 10 });

        result.TotalItems.Should().Be(1);
        result.Items.Should().ContainSingle(item => item.Code == "PRN211");
    }

    [Fact]
    public async Task GetDashboardDataAsync_ReturnsOnlyAuthenticatedFacultyAssignments()
    {
        var department = new Department { Id = Guid.NewGuid(), Code = "SE", Name = "Software Engineering" };
        var currentUserId = Guid.NewGuid().ToString();
        var otherUserId = Guid.NewGuid().ToString();

        var currentFaculty = new Faculty { Id = Guid.NewGuid(), UserId = currentUserId, FacultyId = "F-101", DepartmentId = department.Id, Title = "Dr." };
        var otherFaculty = new Faculty { Id = Guid.NewGuid(), UserId = otherUserId, FacultyId = "F-999", DepartmentId = department.Id, Title = "Prof." };

        var currentCourse = new Course { Id = Guid.NewGuid(), Code = "PRN211", Title = "C# .NET", Credits = 3, DepartmentId = department.Id, AssignedFacultyId = currentFaculty.Id, IsDeleted = false };
        var otherCourse = new Course { Id = Guid.NewGuid(), Code = "DBI202", Title = "Database", Credits = 4, DepartmentId = department.Id, AssignedFacultyId = otherFaculty.Id, IsDeleted = false };

        var activeSemester = new Semester { Id = Guid.NewGuid(), Name = "Fall 2026", IsActive = true, StartDate = new DateTime(2026, 9, 1), EndDate = new DateTime(2026, 12, 31) };
        var studentA = new Student { Id = Guid.NewGuid(), UserId = Guid.NewGuid().ToString(), StudentId = "SE0001", DepartmentId = department.Id, IsDeleted = false };
        var studentB = new Student { Id = Guid.NewGuid(), UserId = Guid.NewGuid().ToString(), StudentId = "SE0002", DepartmentId = department.Id, IsDeleted = false };

        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var mockFacultyRepo = new Mock<IGenericRepository<Faculty>>();
        mockFacultyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Faculty> { currentFaculty, otherFaculty });
        mockFacultyRepo.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Faculty, bool>>>())).ReturnsAsync(new List<Faculty> { currentFaculty });
        mockUnitOfWork.Setup(u => u.Repository<Faculty>()).Returns(mockFacultyRepo.Object);

        var mockCourseRepo = new Mock<IGenericRepository<Course>>();
        mockCourseRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Course> { currentCourse, otherCourse });
        mockCourseRepo.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>())).ReturnsAsync(new List<Course> { currentCourse });
        mockUnitOfWork.Setup(u => u.Repository<Course>()).Returns(mockCourseRepo.Object);

        var mockEnrollmentRepo = new Mock<IGenericRepository<Enrollment>>();
        mockEnrollmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Enrollment>
        {
            new Enrollment { Id = Guid.NewGuid(), StudentId = studentA.Id, CourseId = currentCourse.Id, SemesterId = activeSemester.Id, EnrollmentDate = DateTime.UtcNow.AddDays(-2), IsDeleted = false },
            new Enrollment { Id = Guid.NewGuid(), StudentId = studentB.Id, CourseId = currentCourse.Id, SemesterId = activeSemester.Id, EnrollmentDate = DateTime.UtcNow.AddDays(-1), IsDeleted = false },
            new Enrollment { Id = Guid.NewGuid(), StudentId = studentA.Id, CourseId = otherCourse.Id, SemesterId = activeSemester.Id, EnrollmentDate = DateTime.UtcNow.AddDays(-3), IsDeleted = false }
        });
        mockUnitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(mockEnrollmentRepo.Object);

        var mockSemesterRepo = new Mock<IGenericRepository<Semester>>();
        mockSemesterRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Semester> { activeSemester });
        mockUnitOfWork.Setup(u => u.Repository<Semester>()).Returns(mockSemesterRepo.Object);

        var mockDepartmentRepo = new Mock<IGenericRepository<Department>>();
        mockDepartmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Department> { department });
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDepartmentRepo.Object);

        var mockUserRepo = new Mock<IGenericRepository<AppUser>>();
        mockUserRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppUser> { new AppUser { Id = currentUserId, FirstName = "John", LastName = "Doe", Email = "faculty@sims.com" } });
        mockUnitOfWork.Setup(u => u.Repository<AppUser>()).Returns(mockUserRepo.Object);

        var mockStudentRepo = new Mock<IGenericRepository<Student>>();
        mockStudentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Student> { studentA, studentB });
        mockStudentRepo.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Student, bool>>>())).ReturnsAsync(new List<Student> { studentA, studentB });
        mockUnitOfWork.Setup(u => u.Repository<Student>()).Returns(mockStudentRepo.Object);

        var service = new FacultyService(mockUnitOfWork.Object);
        var dashboard = await service.GetDashboardDataAsync(currentUserId);

        dashboard.LecturerName.Should().Be("John Doe");
        dashboard.MyClassesCount.Should().Be(1);
        dashboard.TotalStudentsInMyClasses.Should().Be(2);
        dashboard.CoursesTeachingCount.Should().Be(1);
        dashboard.ClassesThisWeek.Should().Be(1);
        dashboard.AssignedCourses.Should().ContainSingle(c => c.CourseCode == "PRN211");
    }

    [Fact]
    public async Task GetMyClassesAsync_ReturnsOnlyAssignedClassesAndRespectsFilters()
    {
        var department = new Department { Id = Guid.NewGuid(), Code = "SE", Name = "Software Engineering" };
        var userId = Guid.NewGuid().ToString();
        var lecturer = new Faculty { Id = Guid.NewGuid(), UserId = userId, FacultyId = "F-101", DepartmentId = department.Id, Title = "Dr." };
        var secondFaculty = new Faculty { Id = Guid.NewGuid(), UserId = Guid.NewGuid().ToString(), FacultyId = "F-102", DepartmentId = department.Id, Title = "Prof." };
        var courseA = new Course { Id = Guid.NewGuid(), Code = "PRN211", Title = "C# .NET", DepartmentId = department.Id, AssignedFacultyId = lecturer.Id, IsDeleted = false };
        var courseB = new Course { Id = Guid.NewGuid(), Code = "DBI202", Title = "Database", DepartmentId = department.Id, AssignedFacultyId = secondFaculty.Id, IsDeleted = false };
        var semester = new Semester { Id = Guid.NewGuid(), Name = "Fall 2026", IsActive = true, StartDate = DateTime.UtcNow.AddDays(-5), EndDate = DateTime.UtcNow.AddDays(100) };
        var studentA = new Student { Id = Guid.NewGuid(), StudentId = "SE0001", DepartmentId = department.Id, IsDeleted = false };
        var studentB = new Student { Id = Guid.NewGuid(), StudentId = "SE0002", DepartmentId = department.Id, IsDeleted = false };

        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var mockFacultyRepo = new Mock<IGenericRepository<Faculty>>();
        mockFacultyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Faculty> { lecturer, secondFaculty });
        mockUnitOfWork.Setup(u => u.Repository<Faculty>()).Returns(mockFacultyRepo.Object);

        var mockCourseRepo = new Mock<IGenericRepository<Course>>();
        mockCourseRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Course> { courseA, courseB });
        mockUnitOfWork.Setup(u => u.Repository<Course>()).Returns(mockCourseRepo.Object);

        var mockEnrollmentRepo = new Mock<IGenericRepository<Enrollment>>();
        mockEnrollmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Enrollment>
        {
            new Enrollment { Id = Guid.NewGuid(), StudentId = studentA.Id, CourseId = courseA.Id, SemesterId = semester.Id, EnrollmentDate = DateTime.UtcNow, IsDeleted = false },
            new Enrollment { Id = Guid.NewGuid(), StudentId = studentB.Id, CourseId = courseA.Id, SemesterId = semester.Id, EnrollmentDate = DateTime.UtcNow, IsDeleted = false },
            new Enrollment { Id = Guid.NewGuid(), StudentId = studentA.Id, CourseId = courseB.Id, SemesterId = semester.Id, EnrollmentDate = DateTime.UtcNow, IsDeleted = false }
        });
        mockUnitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(mockEnrollmentRepo.Object);

        var mockSemesterRepo = new Mock<IGenericRepository<Semester>>();
        mockSemesterRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Semester> { semester });
        mockUnitOfWork.Setup(u => u.Repository<Semester>()).Returns(mockSemesterRepo.Object);

        var mockStudentRepo = new Mock<IGenericRepository<Student>>();
        mockStudentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Student> { studentA, studentB });
        mockUnitOfWork.Setup(u => u.Repository<Student>()).Returns(mockStudentRepo.Object);

        var mockDepartmentRepo = new Mock<IGenericRepository<Department>>();
        mockDepartmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Department> { department });
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDepartmentRepo.Object);

        var mockUserRepo = new Mock<IGenericRepository<AppUser>>();
        mockUserRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppUser> { new AppUser { Id = userId, FirstName = "Jane", LastName = "Smith", Email = "jane@sims.com" } });
        mockUnitOfWork.Setup(u => u.Repository<AppUser>()).Returns(mockUserRepo.Object);

        var service = new FacultyService(mockUnitOfWork.Object);
        var result = await service.GetMyClassesAsync(userId, new LecturerClassFilterParams { SearchTerm = "PRN", Page = 1, PageSize = 10 });

        result.TotalItems.Should().Be(1);
        result.Items.Should().ContainSingle(item => item.ClassCode == "PRN211");
        result.Items[0].StudentCount.Should().Be(2);
    }

    [Fact]
    public async Task GetMyClassDetailAsync_RequiresAuthorizedFacultyAssignment()
    {
        var department = new Department { Id = Guid.NewGuid(), Code = "SE", Name = "Software Engineering" };
        var userId = Guid.NewGuid().ToString();
        var lecturer = new Faculty { Id = Guid.NewGuid(), UserId = userId, FacultyId = "F-101", DepartmentId = department.Id, Title = "Dr." };
        var otherFaculty = new Faculty { Id = Guid.NewGuid(), UserId = Guid.NewGuid().ToString(), FacultyId = "F-102", DepartmentId = department.Id, Title = "Prof." };
        var course = new Course { Id = Guid.NewGuid(), Code = "PRN211", Title = "C# .NET", DepartmentId = department.Id, AssignedFacultyId = lecturer.Id, IsDeleted = false };
        var otherCourse = new Course { Id = Guid.NewGuid(), Code = "DBI202", Title = "Database", DepartmentId = department.Id, AssignedFacultyId = otherFaculty.Id, IsDeleted = false };
        var semester = new Semester { Id = Guid.NewGuid(), Name = "Fall 2026", IsActive = true, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddDays(100) };
        var student = new Student { Id = Guid.NewGuid(), StudentId = "SE0001", DepartmentId = department.Id, IsDeleted = false };

        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var mockFacultyRepo = new Mock<IGenericRepository<Faculty>>();
        mockFacultyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Faculty> { lecturer, otherFaculty });
        mockUnitOfWork.Setup(u => u.Repository<Faculty>()).Returns(mockFacultyRepo.Object);

        var mockCourseRepo = new Mock<IGenericRepository<Course>>();
        mockCourseRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Course> { course, otherCourse });
        mockUnitOfWork.Setup(u => u.Repository<Course>()).Returns(mockCourseRepo.Object);

        var mockEnrollmentRepo = new Mock<IGenericRepository<Enrollment>>();
        mockEnrollmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Enrollment>
        {
            new Enrollment { Id = Guid.NewGuid(), StudentId = student.Id, CourseId = course.Id, SemesterId = semester.Id, EnrollmentDate = DateTime.UtcNow, IsDeleted = false }
        });
        mockUnitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(mockEnrollmentRepo.Object);

        var mockStudentRepo = new Mock<IGenericRepository<Student>>();
        mockStudentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Student> { student });
        mockUnitOfWork.Setup(u => u.Repository<Student>()).Returns(mockStudentRepo.Object);

        var mockSemesterRepo = new Mock<IGenericRepository<Semester>>();
        mockSemesterRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Semester> { semester });
        mockUnitOfWork.Setup(u => u.Repository<Semester>()).Returns(mockSemesterRepo.Object);

        var mockDepartmentRepo = new Mock<IGenericRepository<Department>>();
        mockDepartmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Department> { department });
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDepartmentRepo.Object);

        var mockUserRepo = new Mock<IGenericRepository<AppUser>>();
        mockUserRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppUser> { new AppUser { Id = userId, FirstName = "Jane", LastName = "Smith", Email = "jane@sims.com" } });
        mockUnitOfWork.Setup(u => u.Repository<AppUser>()).Returns(mockUserRepo.Object);

        var service = new FacultyService(mockUnitOfWork.Object);

        var authorized = await service.GetMyClassDetailAsync(userId, course.Id);
        authorized.Should().NotBeNull();
        authorized!.Students.Should().ContainSingle(s => s.StudentCode == "SE0001");

        var unauthorized = await service.GetMyClassDetailAsync(userId, otherCourse.Id);
        unauthorized.Should().BeNull();
    }
}
