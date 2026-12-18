using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Tests;

public class StudentServiceUnitTests
{
    [Fact]
    public async Task GetAllStudentsAsync_MapsDepartmentNameAndFallback()
    {
        var departmentId = Guid.NewGuid();
        var student = new Student { Id = Guid.NewGuid(), UserId = "user-1", StudentId = "S001", DepartmentId = departmentId };
        var unitOfWork = new Mock<IUnitOfWork>();
        var studentRepository = RepositoryWithAll(new List<Student> { student });
        var departmentRepository = RepositoryWithAll(new List<Department> { new() { Id = departmentId, Name = "Software" } });
        unitOfWork.Setup(u => u.Repository<Student>()).Returns(studentRepository.Object);
        unitOfWork.Setup(u => u.Repository<Department>()).Returns(departmentRepository.Object);

        var result = await new StudentService(unitOfWork.Object).GetAllStudentsAsync();

        result.Should().ContainSingle().Which.DepartmentName.Should().Be("Software");
        result.Single().UserId.Should().Be("user-1");
    }

    [Fact]
    public async Task CreateUpdateAndDeleteStudentAsync_PersistsExpectedChanges()
    {
        var student = new Student { Id = Guid.NewGuid(), StudentId = "S001" };
        var students = new List<Student>();
        var repository = new Mock<IGenericRepository<Student>>();
        repository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Guid id) => students.FirstOrDefault(s => s.Id == id));
        repository.Setup(r => r.AddAsync(It.IsAny<Student>())).Callback<Student>(students.Add).Returns(Task.CompletedTask);
        repository.Setup(r => r.Update(It.IsAny<Student>()));
        repository.Setup(r => r.Remove(It.IsAny<Student>())).Callback<Student>(student => students.Remove(student));

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.Repository<Student>()).Returns(repository.Object);
        unitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(Mock.Of<IGenericRepository<Enrollment>>());
        unitOfWork.Setup(u => u.Repository<AcademicRecord>()).Returns(Mock.Of<IGenericRepository<AcademicRecord>>());
        unitOfWork.Setup(u => u.CompleteAsync()).ReturnsAsync(1);
        var service = new StudentService(unitOfWork.Object);

        (await service.CreateStudentAsync(new CreateStudentDto { UserId = "user-1", StudentId = "S001", Address = "Old", DepartmentId = Guid.NewGuid() })).Should().BeTrue();
        var created = students.Single();
        (await service.UpdateStudentAsync(new UpdateStudentDto { Id = created.Id, Address = "New", DepartmentId = created.DepartmentId })).Should().BeTrue();
        created.Address.Should().Be("New");
        (await service.DeleteStudentAsync(created.Id)).Should().BeTrue();
        students.Should().BeEmpty();
        (await service.GetStudentByIdAsync(created.Id)).Should().BeNull();
    }

    private static Mock<IGenericRepository<T>> RepositoryWithAll<T>(IEnumerable<T> entities) where T : class
    {
        var repository = new Mock<IGenericRepository<T>>();
        repository.Setup(r => r.GetAllAsync()).ReturnsAsync(entities);
        return repository;
    }
}

public class StudentPortalServiceUnitTests
{
    [Fact]
    public async Task EnrollInCourseAsync_RejectsDuplicatesAndDropRemovesEnrollment()
    {
        var userId = "student-user";
        var student = new Student { Id = Guid.NewGuid(), UserId = userId };
        var semester = new Semester { Id = Guid.NewGuid(), IsActive = true };
        var course = new Course { Id = Guid.NewGuid() };
        var enrollments = new List<Enrollment>();
        var unitOfWork = new Mock<IUnitOfWork>();

        var studentRepository = new Mock<IGenericRepository<Student>>();
        studentRepository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Student, bool>>>() ))
            .ReturnsAsync((Expression<Func<Student, bool>> predicate) => new[] { student }.AsQueryable().Where(predicate).ToList());
        unitOfWork.Setup(u => u.Repository<Student>()).Returns(studentRepository.Object);

        var semesterRepository = new Mock<IGenericRepository<Semester>>();
        semesterRepository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Semester, bool>>>() ))
            .ReturnsAsync((Expression<Func<Semester, bool>> predicate) => new[] { semester }.AsQueryable().Where(predicate).ToList());
        unitOfWork.Setup(u => u.Repository<Semester>()).Returns(semesterRepository.Object);

        var courseRepository = new Mock<IGenericRepository<Course>>();
        courseRepository.Setup(r => r.GetByIdAsync(course.Id)).ReturnsAsync(course);
        unitOfWork.Setup(u => u.Repository<Course>()).Returns(courseRepository.Object);

        var enrollmentRepository = new Mock<IGenericRepository<Enrollment>>();
        enrollmentRepository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Enrollment, bool>>>() ))
            .ReturnsAsync((Expression<Func<Enrollment, bool>> predicate) => enrollments.AsQueryable().Where(predicate).ToList());
        enrollmentRepository.Setup(r => r.AddAsync(It.IsAny<Enrollment>())).Callback<Enrollment>(enrollments.Add).Returns(Task.CompletedTask);
        enrollmentRepository.Setup(r => r.Remove(It.IsAny<Enrollment>())).Callback<Enrollment>(enrollment => enrollments.Remove(enrollment));
        unitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(enrollmentRepository.Object);
        unitOfWork.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var service = new StudentPortalService(unitOfWork.Object);

        (await service.EnrollInCourseAsync(userId, course.Id)).Should().BeTrue();
        (await service.EnrollInCourseAsync(userId, course.Id)).Should().BeFalse();
        enrollments.Should().ContainSingle();
        (await service.DropCourseAsync(userId, course.Id)).Should().BeTrue();
        enrollments.Should().BeEmpty();
    }

    [Fact]
    public async Task GetRegistrationPageAsync_FiltersAndPagesCourses()
    {
        var student = new Student { Id = Guid.NewGuid(), UserId = "student-user" };
        var semester = new Semester { Id = Guid.NewGuid(), Name = "Fall", IsActive = true };
        var courses = Enumerable.Range(1, 6).Select(i => new Course { Id = Guid.NewGuid(), Code = $"CS{i:000}", Title = $"Course {i}" }).ToList();
        var unitOfWork = new Mock<IUnitOfWork>();

        var studentRepository = new Mock<IGenericRepository<Student>>();
        studentRepository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Student, bool>>>() ))
            .ReturnsAsync((Expression<Func<Student, bool>> predicate) => new[] { student }.AsQueryable().Where(predicate).ToList());
        unitOfWork.Setup(u => u.Repository<Student>()).Returns(studentRepository.Object);
        var semesterRepository = new Mock<IGenericRepository<Semester>>();
        semesterRepository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Semester, bool>>>() ))
            .ReturnsAsync((Expression<Func<Semester, bool>> predicate) => new[] { semester }.AsQueryable().Where(predicate).ToList());
        unitOfWork.Setup(u => u.Repository<Semester>()).Returns(semesterRepository.Object);
        var courseRepository = new Mock<IGenericRepository<Course>>();
        courseRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(courses);
        unitOfWork.Setup(u => u.Repository<Course>()).Returns(courseRepository.Object);
        var departmentRepository = new Mock<IGenericRepository<Department>>();
        departmentRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Department>());
        unitOfWork.Setup(u => u.Repository<Department>()).Returns(departmentRepository.Object);
        var facultyRepository = new Mock<IGenericRepository<Faculty>>();
        facultyRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Faculty>());
        unitOfWork.Setup(u => u.Repository<Faculty>()).Returns(facultyRepository.Object);
        var userRepository = new Mock<IGenericRepository<AppUser>>();
        userRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppUser>());
        unitOfWork.Setup(u => u.Repository<AppUser>()).Returns(userRepository.Object);
        var enrollmentRepository = new Mock<IGenericRepository<Enrollment>>();
        enrollmentRepository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Enrollment, bool>>>() )).ReturnsAsync(new List<Enrollment>());
        unitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(enrollmentRepository.Object);

        var result = await new StudentPortalService(unitOfWork.Object).GetRegistrationPageAsync("student-user", "CS", 2, 5);

        result.Courses.Should().ContainSingle().Which.Code.Should().Be("CS006");
        result.TotalPages.Should().Be(2);
        result.Page.Should().Be(2);
    }
}

public class FacultyServiceUnitTests
{
    [Fact]
    public async Task GetAssignedCoursesAsync_ReturnsOnlyCoursesAssignedToCurrentFaculty()
    {
        var userId = "faculty-user";
        var faculty = new Faculty { Id = Guid.NewGuid(), UserId = userId };
        var ownCourse = new Course { Id = Guid.NewGuid(), AssignedFacultyId = faculty.Id };
        var otherCourse = new Course { Id = Guid.NewGuid(), AssignedFacultyId = Guid.NewGuid() };
        var unitOfWork = new Mock<IUnitOfWork>();
        var facultyRepository = new Mock<IGenericRepository<Faculty>>();
        facultyRepository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Faculty, bool>>>() )).ReturnsAsync(new[] { faculty });
        unitOfWork.Setup(u => u.Repository<Faculty>()).Returns(facultyRepository.Object);
        var courseRepository = new Mock<IGenericRepository<Course>>();
        courseRepository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Course, bool>>>() )).ReturnsAsync(new[] { ownCourse });
        unitOfWork.Setup(u => u.Repository<Course>()).Returns(courseRepository.Object);

        var result = await new FacultyService(unitOfWork.Object).GetAssignedCoursesAsync(userId);

        result.Should().ContainSingle().Which.Id.Should().Be(ownCourse.Id);
        courseRepository.Verify(r => r.FindAsync(It.Is<Expression<Func<Course, bool>>>(expression => expression.Compile()(ownCourse) && !expression.Compile()(otherCourse))), Times.Once);
    }

    [Fact]
    public async Task UpdateGradesAsync_RejectsMixedCoursesOrMissingRecordsBeforeChangingGrades()
    {
        var enrollment = new Enrollment { CourseId = Guid.NewGuid(), Grade = 6, Student = new Student(), Semester = new Semester() };
        var other = new Enrollment { CourseId = Guid.NewGuid(), Grade = 7, Student = new Student(), Semester = new Semester() };
        var enrollmentRepository = new Mock<IGenericRepository<Enrollment>>();
        enrollmentRepository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Enrollment, bool>>>()))
            .ReturnsAsync((Expression<Func<Enrollment, bool>> predicate) =>
                new[] { enrollment, other }.AsQueryable().Where(predicate).ToList());
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(enrollmentRepository.Object);
        var service = new FacultyService(unitOfWork.Object);

        foreach (var invalidId in new[] { other.Id, Guid.NewGuid(), enrollment.Id, Guid.Empty })
        {
            var saved = await service.UpdateGradesAsync(enrollment.CourseId, new[]
            {
                new CourseGradeUpdateDto { EnrollmentId = enrollment.Id, Grade = 9 },
                new CourseGradeUpdateDto { EnrollmentId = invalidId, Grade = 8 }
            });

            saved.Should().BeFalse();
            enrollment.Grade.Should().Be(6);
            other.Grade.Should().Be(7);
        }

        enrollmentRepository.Verify(r => r.Update(It.IsAny<Enrollment>()), Times.Never);
        unitOfWork.Verify(u => u.CompleteAsync(), Times.Never);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-0.1)]
    [InlineData(10.1)]
    public async Task UpdateGradesAsync_RejectsInvalidScoresBeforeQuerying(double grade)
    {
        var service = new FacultyService(new Mock<IUnitOfWork>(MockBehavior.Strict).Object);
        var saved = await service.UpdateGradesAsync(Guid.NewGuid(), new[]
        {
            new CourseGradeUpdateDto { EnrollmentId = Guid.NewGuid(), Grade = grade }
        });

        saved.Should().BeFalse();
    }
}
