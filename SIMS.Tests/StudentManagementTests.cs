using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;
using SIMS.Persistence.Repositories;
using SIMS.Web.Controllers;

namespace SIMS.Tests;

public class StudentManagementTests : IDisposable
{
    private readonly ServiceProvider _services;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<AppUser> _users;
    private readonly CreateStudentDto _form;

    public StudentManagementTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<AppUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
        _services = services.BuildServiceProvider();
        _db = _services.GetRequiredService<ApplicationDbContext>();
        _users = _services.GetRequiredService<UserManager<AppUser>>();

        var department = new Department { Code = "SE", Name = "Software Engineering" };
        _db.Departments.Add(department);
        _db.Roles.Add(new IdentityRole("Student") { NormalizedName = "STUDENT" });
        _db.SaveChanges();
        _form = new CreateStudentDto
        {
            StudentId = "SE12345",
            FirstName = "An",
            LastName = "Nguyễn",
            DepartmentId = department.Id,
            DateOfBirth = new DateTime(2001, 2, 3)
        };
    }

    private StudentsController Controller() =>
        new(new StudentService(new UnitOfWork(_db)), _users, _db, NullLogger<StudentsController>.Instance)
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>())
        };

    [Fact]
    public async Task StudentForm_CreatesEditsAndDeletesLinkedAccount()
    {
        Assert.True(Validator.TryValidateObject(_form, new ValidationContext(_form), null, true));
        Assert.IsType<RedirectToActionResult>(await Controller().Create(_form, "NewUser!84"));
        _db.ChangeTracker.Clear();
        var student = await _db.Students.SingleAsync();
        var user = await _db.Users.SingleAsync();
        Assert.Equal(user.Id, student.UserId);
        Assert.Equal("se12345@sims.com", user.Email);
        Assert.True(await _users.IsInRoleAsync(user, "Student"));
        Assert.True(await _users.CheckPasswordAsync(user, "NewUser!84"));

        var edit = Assert.IsType<ViewResult>(await Controller().Edit(student.Id));
        var form = Assert.IsType<UpdateStudentDto>(edit.Model);
        Assert.Equal("An", form.FirstName);
        form.FirstName = "Bình";
        form.Address = "Hà Nội";
        Assert.IsType<RedirectToActionResult>(await Controller().Edit(student.Id, form));
        _db.ChangeTracker.Clear();
        Assert.Equal("Bình", (await _db.Users.SingleAsync()).FirstName);
        Assert.Equal("Hà Nội", (await _db.Students.SingleAsync()).Address);

        await Controller().Delete(student.Id);
        Assert.Empty(await _db.Students.ToListAsync());
        Assert.Empty(await _db.Users.ToListAsync());
    }

    [Theory]
    [InlineData("duplicate")]
    [InlineData("department")]
    [InlineData("birthday")]
    [InlineData("password")]
    public async Task InvalidStudent_DoesNotCreateAnAccount(string reason)
    {
        if (reason == "duplicate")
        {
            _db.Students.Add(new Student { StudentId = "se12345", UserId = "existing", DepartmentId = _form.DepartmentId });
            await _db.SaveChangesAsync();
        }
        if (reason == "department") _form.DepartmentId = Guid.NewGuid();
        if (reason == "birthday") _form.DateOfBirth = DateTime.Today.AddDays(1);

        var controller = Controller();
        var result = await controller.Create(_form, reason == "password" ? null : "NewUser!84");
        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Empty(await _db.Users.ToListAsync());
        Assert.Equal(reason == "duplicate" ? 1 : 0, await _db.Students.CountAsync());
    }

    [Theory]
    [InlineData("enrollment")]
    [InlineData("archived-enrollment")]
    [InlineData("record")]
    [InlineData("archived-record")]
    [InlineData("shared")]
    public async Task ProtectedStudent_KeepsProfileAndAccount(string reason)
    {
        await Controller().Create(_form, "NewUser!84");
        var student = await _db.Students.SingleAsync();
        if (reason is "enrollment" or "archived-enrollment")
            _db.Enrollments.Add(new Enrollment { StudentId = student.Id, IsDeleted = reason == "archived-enrollment" });
        if (reason is "record" or "archived-record")
            _db.AcademicRecords.Add(new AcademicRecord { StudentId = student.Id, IsDeleted = reason == "archived-record" });
        if (reason == "shared") _db.Faculties.Add(new Faculty { UserId = student.UserId, DepartmentId = student.DepartmentId });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var controller = Controller();
        await controller.Delete(student.Id);
        Assert.NotNull(controller.TempData["ErrorMessage"]);
        Assert.Equal(student.Id, (await _db.Students.SingleAsync()).Id);
        Assert.Equal(student.UserId, (await _db.Users.SingleAsync()).Id);
    }

    public void Dispose() => _services.Dispose();
}
