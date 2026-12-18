using FluentAssertions;
using Moq;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using Xunit;

namespace SIMS.Tests;

public class AdminDashboardServiceTests
{
    [Fact]
    public async Task GetDashboardDataAsync_WithEmptyDatabase_ReturnsGracefulZeroes()
    {
        // Arrange
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var mockStudentRepo = new Mock<IGenericRepository<Student>>();
        mockStudentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Student>());
        mockUnitOfWork.Setup(u => u.Repository<Student>()).Returns(mockStudentRepo.Object);

        var mockFacultyRepo = new Mock<IGenericRepository<Faculty>>();
        mockFacultyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Faculty>());
        mockUnitOfWork.Setup(u => u.Repository<Faculty>()).Returns(mockFacultyRepo.Object);

        var mockDeptRepo = new Mock<IGenericRepository<Department>>();
        mockDeptRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Department>());
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDeptRepo.Object);

        var mockCourseRepo = new Mock<IGenericRepository<Course>>();
        mockCourseRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Course>());
        mockUnitOfWork.Setup(u => u.Repository<Course>()).Returns(mockCourseRepo.Object);

        var mockEnrollRepo = new Mock<IGenericRepository<Enrollment>>();
        mockEnrollRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Enrollment>());
        mockUnitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(mockEnrollRepo.Object);

        var mockSemesterRepo = new Mock<IGenericRepository<Semester>>();
        mockSemesterRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Semester>());
        mockUnitOfWork.Setup(u => u.Repository<Semester>()).Returns(mockSemesterRepo.Object);

        var mockUserRepo = new Mock<IGenericRepository<AppUser>>();
        mockUserRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppUser>());
        mockUnitOfWork.Setup(u => u.Repository<AppUser>()).Returns(mockUserRepo.Object);

        var mockAuditRepo = new Mock<IGenericRepository<AuditLog>>();
        mockAuditRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AuditLog>());
        mockUnitOfWork.Setup(u => u.Repository<AuditLog>()).Returns(mockAuditRepo.Object);

        var service = new AdminDashboardService(mockUnitOfWork.Object);

        // Act
        var result = await service.GetDashboardDataAsync();

        // Assert
        result.Should().NotBeNull();
        result.TotalStudents.Should().Be(0);
        result.TotalLecturers.Should().Be(0);
        result.TotalFaculties.Should().Be(0);
        result.TotalCourses.Should().Be(0);
        result.TotalEnrollments.Should().Be(0);
        result.StudentsByDepartment.Should().BeEmpty();
        result.CourseEnrollmentStats.Should().BeEmpty();
        result.RecentActivities.Should().BeEmpty();
        result.RecentStudents.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDashboardDataAsync_WithData_ComputesStatisticsCorrectly()
    {
        // Arrange
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var deptSe = new Department { Id = Guid.NewGuid(), Code = "SE", Name = "Software Engineering" };
        var deptBa = new Department { Id = Guid.NewGuid(), Code = "BA", Name = "Business Administration" };

        var student1 = new Student { Id = Guid.NewGuid(), StudentId = "SE001", DepartmentId = deptSe.Id };
        var student2 = new Student { Id = Guid.NewGuid(), StudentId = "SE002", DepartmentId = deptSe.Id };
        var student3 = new Student { Id = Guid.NewGuid(), StudentId = "BA001", DepartmentId = deptBa.Id };

        var course1 = new Course { Id = Guid.NewGuid(), Code = "PRN211", Title = "C# .NET", Credits = 3, DepartmentId = deptSe.Id };

        var enrollment1 = new Enrollment { Id = Guid.NewGuid(), StudentId = student1.Id, CourseId = course1.Id, EnrollmentDate = DateTime.UtcNow };

        var mockStudentRepo = new Mock<IGenericRepository<Student>>();
        mockStudentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Student> { student1, student2, student3 });
        mockUnitOfWork.Setup(u => u.Repository<Student>()).Returns(mockStudentRepo.Object);

        var mockFacultyRepo = new Mock<IGenericRepository<Faculty>>();
        mockFacultyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Faculty> { new Faculty { Id = Guid.NewGuid(), FacultyId = "F1" } });
        mockUnitOfWork.Setup(u => u.Repository<Faculty>()).Returns(mockFacultyRepo.Object);

        var mockDeptRepo = new Mock<IGenericRepository<Department>>();
        mockDeptRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Department> { deptSe, deptBa });
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDeptRepo.Object);

        var mockCourseRepo = new Mock<IGenericRepository<Course>>();
        mockCourseRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Course> { course1 });
        mockUnitOfWork.Setup(u => u.Repository<Course>()).Returns(mockCourseRepo.Object);

        var mockEnrollRepo = new Mock<IGenericRepository<Enrollment>>();
        mockEnrollRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Enrollment> { enrollment1 });
        mockUnitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(mockEnrollRepo.Object);

        var mockSemesterRepo = new Mock<IGenericRepository<Semester>>();
        mockSemesterRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Semester> { new Semester { Name = "Fall 2026", IsActive = true } });
        mockUnitOfWork.Setup(u => u.Repository<Semester>()).Returns(mockSemesterRepo.Object);

        var mockUserRepo = new Mock<IGenericRepository<AppUser>>();
        mockUserRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppUser>());
        mockUnitOfWork.Setup(u => u.Repository<AppUser>()).Returns(mockUserRepo.Object);

        var mockAuditRepo = new Mock<IGenericRepository<AuditLog>>();
        mockAuditRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AuditLog>());
        mockUnitOfWork.Setup(u => u.Repository<AuditLog>()).Returns(mockAuditRepo.Object);

        var service = new AdminDashboardService(mockUnitOfWork.Object);

        // Act
        var result = await service.GetDashboardDataAsync();

        // Assert
        result.TotalStudents.Should().Be(3);
        result.TotalLecturers.Should().Be(1);
        result.TotalFaculties.Should().Be(2);
        result.TotalCourses.Should().Be(1);
        result.TotalEnrollments.Should().Be(1);
        result.ActiveSemesterName.Should().Be("Fall 2026");

        // Department stats
        result.StudentsByDepartment.Should().HaveCount(2);
        var seStat = result.StudentsByDepartment.First(d => d.DepartmentCode == "SE");
        seStat.StudentCount.Should().Be(2);
        seStat.Percentage.Should().BeApproximately(66.7, 0.1);

        var baStat = result.StudentsByDepartment.First(d => d.DepartmentCode == "BA");
        baStat.StudentCount.Should().Be(1);
        baStat.Percentage.Should().BeApproximately(33.3, 0.1);

        // Course enrollments
        result.CourseEnrollmentStats.Should().HaveCount(1);
        result.CourseEnrollmentStats[0].EnrolledCount.Should().Be(1);
    }
}
