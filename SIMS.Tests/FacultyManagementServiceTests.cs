using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using SIMS.Persistence.Data;
using SIMS.Persistence.Repositories;
using Xunit;

namespace SIMS.Tests;

public class FacultyManagementServiceTests
{
    [Fact]
    public async Task CreateFacultyAsync_WithDuplicateCode_ReturnsFailure()
    {
        // Arrange
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var existingDept = new Department { Id = Guid.NewGuid(), Code = "SE", Name = "Software Engineering" };

        var mockDeptRepo = new Mock<IGenericRepository<Department>>();
        mockDeptRepo.Setup(r => r.GetAllIncludingDeletedAsync()).ReturnsAsync(new List<Department> { existingDept });
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDeptRepo.Object);

        var service = new FacultyManagementService(mockUnitOfWork.Object);

        // Act
        var result = await service.CreateFacultyAsync(new CreateFacultyDto
        {
            Code = "se", // lowercase duplicate
            Name = "Another SE Department"
        });

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("đã tồn tại");
    }

    [Fact]
    public async Task CreateFacultyAsync_WithNewCode_ReturnsSuccess()
    {
        // Arrange
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var mockDeptRepo = new Mock<IGenericRepository<Department>>();
        mockDeptRepo.Setup(r => r.GetAllIncludingDeletedAsync()).ReturnsAsync(new List<Department>());
        mockDeptRepo.Setup(r => r.AddAsync(It.IsAny<Department>())).Returns(Task.CompletedTask);
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDeptRepo.Object);
        mockUnitOfWork.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var service = new FacultyManagementService(mockUnitOfWork.Object);

        // Act
        var result = await service.CreateFacultyAsync(new CreateFacultyDto
        {
            Code = "AI",
            Name = "Artificial Intelligence",
            Description = "Khoa Trí tuệ nhân tạo"
        });

        // Assert
        result.Success.Should().BeTrue();
        result.Id.Should().NotBeNull();
        mockDeptRepo.Verify(r => r.AddAsync(It.Is<Department>(d => d.Code == "AI")), Times.Once);
        mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
    }

    [Fact]
    public async Task InactiveDepartment_IsListedOnlyForManagementAndCanBeReactivated()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new ApplicationDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var service = new FacultyManagementService(unitOfWork);

        var created = await service.CreateFacultyAsync(new CreateFacultyDto
        {
            Code = "ENG", Name = "O'Brien & Co.", IsActive = false
        });
        created.Success.Should().BeTrue();
        context.ChangeTracker.Clear();
        (await context.Departments.AnyAsync()).Should().BeFalse();

        var inactive = await service.GetFacultiesAsync(new FacultyFilterParams { Status = "inactive" });
        inactive.Items.Should().ContainSingle().Which.Id.Should().Be(created.Id!.Value);
        inactive.ActiveFacultiesCount.Should().Be(0);
        inactive.TotalFacultiesCount.Should().Be(1);
        context.ChangeTracker.Clear();
        var details = await service.GetFacultyByIdAsync(created.Id.Value);
        details!.Name.Should().Be("O'Brien & Co.");
        details.IsActive.Should().BeFalse();

        var duplicate = await service.CreateFacultyAsync(new CreateFacultyDto { Code = " eng ", Name = "English" });
        duplicate.Success.Should().BeFalse();
        context.ChangeTracker.Clear();
        var updated = await service.UpdateFacultyAsync(new UpdateFacultyDto
        {
            Id = created.Id.Value, Code = "ENG", Name = details.Name, IsActive = true
        });
        updated.Success.Should().BeTrue();
        (await context.Departments.SingleAsync()).Id.Should().Be(created.Id.Value);
    }

    [Fact]
    public async Task CanDeleteFacultyAsync_WhenHasAssociatedStudents_ReturnsFalseWithDetails()
    {
        // Arrange
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var deptId = Guid.NewGuid();
        var dept = new Department { Id = deptId, Code = "SE", Name = "Software Engineering" };

        var mockDeptRepo = new Mock<IGenericRepository<Department>>();
        mockDeptRepo.Setup(r => r.GetByIdAsync(deptId)).ReturnsAsync(dept);
        mockDeptRepo.Setup(r => r.GetAllIncludingDeletedAsync()).ReturnsAsync(new[] { dept });
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDeptRepo.Object);

        var mockStudentRepo = new Mock<IGenericRepository<Student>>();
        mockStudentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Student>
        {
            new Student { Id = Guid.NewGuid(), StudentId = "SE12345", DepartmentId = deptId, IsDeleted = false }
        });
        mockUnitOfWork.Setup(u => u.Repository<Student>()).Returns(mockStudentRepo.Object);

        var mockFacultyRepo = new Mock<IGenericRepository<Faculty>>();
        mockFacultyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Faculty>());
        mockUnitOfWork.Setup(u => u.Repository<Faculty>()).Returns(mockFacultyRepo.Object);

        var mockCourseRepo = new Mock<IGenericRepository<Course>>();
        mockCourseRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Course>());
        mockUnitOfWork.Setup(u => u.Repository<Course>()).Returns(mockCourseRepo.Object);

        var service = new FacultyManagementService(mockUnitOfWork.Object);

        // Act
        var check = await service.CanDeleteFacultyAsync(deptId);

        // Assert
        check.CanDelete.Should().BeFalse();
        check.Message.Should().Contain("sinh viên");

        var update = await service.UpdateFacultyAsync(new UpdateFacultyDto
        {
            Id = deptId, Code = "OTHER", Name = "Renamed", IsActive = false
        });
        update.Success.Should().BeFalse();
        update.Message.Should().Contain("sinh viên");
        dept.Code.Should().Be("SE");
        dept.IsDeleted.Should().BeFalse();
        mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Never);
    }

    [Fact]
    public async Task DeleteFacultyAsync_WhenSafeWithoutRelationships_ReturnsSuccess()
    {
        // Arrange
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var deptId = Guid.NewGuid();
        var dept = new Department { Id = deptId, Code = "NEW", Name = "New Empty Dept", IsDeleted = false };

        var mockDeptRepo = new Mock<IGenericRepository<Department>>();
        mockDeptRepo.Setup(r => r.GetByIdAsync(deptId)).ReturnsAsync(dept);
        mockDeptRepo.Setup(r => r.Update(It.IsAny<Department>()));
        mockUnitOfWork.Setup(u => u.Repository<Department>()).Returns(mockDeptRepo.Object);

        var mockStudentRepo = new Mock<IGenericRepository<Student>>();
        mockStudentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Student>());
        mockUnitOfWork.Setup(u => u.Repository<Student>()).Returns(mockStudentRepo.Object);

        var mockFacultyRepo = new Mock<IGenericRepository<Faculty>>();
        mockFacultyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Faculty>());
        mockUnitOfWork.Setup(u => u.Repository<Faculty>()).Returns(mockFacultyRepo.Object);

        var mockCourseRepo = new Mock<IGenericRepository<Course>>();
        mockCourseRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Course>());
        mockUnitOfWork.Setup(u => u.Repository<Course>()).Returns(mockCourseRepo.Object);

        mockUnitOfWork.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var service = new FacultyManagementService(mockUnitOfWork.Object);

        // Act
        var result = await service.DeleteFacultyAsync(deptId);

        // Assert
        result.Success.Should().BeTrue();
        dept.IsDeleted.Should().BeTrue();
        mockDeptRepo.Verify(r => r.Update(dept), Times.Once);
        mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
    }
}
