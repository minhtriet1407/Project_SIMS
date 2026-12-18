using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;
using SIMS.Web.Controllers;
using SIMS.Web.Models;

namespace SIMS.Tests;

public class ChangePasswordTests : IDisposable
{
    private readonly ServiceProvider _services;
    private readonly UserManager<AppUser> _users;
    private readonly Mock<SignInManager<AppUser>> _signIn;
    private readonly AppUser _user = new() { UserName = "test@example.com" };
    private readonly AccountController _controller;
    private readonly ChangePasswordViewModel _form = new()
    {
        CurrentPassword = "Old!Pass1",
        NewPassword = "New!Pass2",
        ConfirmPassword = "New!Pass2"
    };

    public ChangePasswordTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<AppUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
        _services = services.BuildServiceProvider();
        _users = _services.GetRequiredService<UserManager<AppUser>>();
        _signIn = new Mock<SignInManager<AppUser>>(_users, Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IUserClaimsPrincipalFactory<AppUser>>(), Options.Create(_users.Options),
            NullLogger<SignInManager<AppUser>>.Instance, Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<AppUser>>());
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, _user.Id) }, "test"))
        };
        _controller = new AccountController(_signIn.Object, _users, null!, NullLogger<AccountController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = context },
            TempData = new TempDataDictionary(context, Mock.Of<ITempDataProvider>())
        };
    }

    [Fact]
    public async Task CorrectPassword_UpdatesCurrentAccountAndRefreshesSession()
    {
        Assert.True((await _users.CreateAsync(_user, _form.CurrentPassword)).Succeeded);
        Assert.IsType<ViewResult>(await _controller.ChangePassword());
        var redirect = Assert.IsType<RedirectToActionResult>(await _controller.ChangePassword(_form));
        Assert.Equal(nameof(AccountController.ChangePassword), redirect.ActionName);
        Assert.False(await _users.CheckPasswordAsync(_user, _form.CurrentPassword));
        Assert.True(await _users.CheckPasswordAsync(_user, _form.NewPassword));
        _signIn.Verify(s => s.RefreshSignInAsync(_user), Times.Once);
    }

    [Fact]
    public async Task IncorrectPassword_ShowsErrorAndKeepsExistingPassword()
    {
        Assert.True((await _users.CreateAsync(_user, "Existing!1")).Succeeded);
        Assert.IsType<ViewResult>(await _controller.ChangePassword(_form));
        Assert.Contains(nameof(_form.CurrentPassword), _controller.ModelState.Keys);
        Assert.True(await _users.CheckPasswordAsync(_user, "Existing!1"));
        _signIn.Verify(s => s.RefreshSignInAsync(It.IsAny<AppUser>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InactiveOrMissingAccount_CannotUseForm(bool exists)
    {
        _user.IsActive = false;
        if (exists) Assert.True((await _users.CreateAsync(_user, _form.CurrentPassword)).Succeeded);
        Assert.IsType<ForbidResult>(await _controller.ChangePassword());
        Assert.IsType<ForbidResult>(await _controller.ChangePassword(_form));
        _signIn.Verify(s => s.RefreshSignInAsync(It.IsAny<AppUser>()), Times.Never);
    }

    [Fact]
    public async Task AccountWithoutPassword_CannotSetOneFromChangeForm()
    {
        Assert.True((await _users.CreateAsync(_user)).Succeeded);
        var view = Assert.IsType<ViewResult>(await _controller.ChangePassword());
        Assert.Equal(false, view.ViewData["HasLocalPassword"]);
        Assert.IsType<ForbidResult>(await _controller.ChangePassword(_form));
        Assert.False(await _users.HasPasswordAsync(_user));
    }

    [Fact]
    public async Task MismatchedConfirmation_DoesNotChangePassword()
    {
        Assert.True((await _users.CreateAsync(_user, _form.CurrentPassword)).Succeeded);
        _form.ConfirmPassword = "Other!Pass3";
        var errors = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(_form, new ValidationContext(_form), errors, true));
        _controller.ModelState.AddModelError(nameof(_form.ConfirmPassword), Assert.Single(errors).ErrorMessage!);
        Assert.IsType<ViewResult>(await _controller.ChangePassword(_form));
        Assert.True(await _users.CheckPasswordAsync(_user, _form.CurrentPassword));
        _signIn.Verify(s => s.RefreshSignInAsync(It.IsAny<AppUser>()), Times.Never);
    }

    public void Dispose() => _services.Dispose();
}
