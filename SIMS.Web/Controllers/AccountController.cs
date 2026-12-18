using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Domain.Entities;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<AppUser> _signInManager;
    private readonly UserManager<AppUser> _userManager;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        SignInManager<AppUser> signInManager,
        UserManager<AppUser> userManager,
        IWebHostEnvironment environment,
        ILogger<AccountController> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _environment = environment;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser != null)
            {
                return await RedirectToUserRoleDestinationAsync(currentUser, returnUrl);
            }
        }

        // Clear existing external cookie to ensure a clean login process
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        var externalSchemes = await _signInManager.GetExternalAuthenticationSchemesAsync();

        var model = new LoginViewModel
        {
            ReturnUrl = returnUrl,
            ExternalLogins = externalSchemes.ToList()
        };

        if (TempData["ErrorMessage"] != null)
        {
            model.ErrorMessage = TempData["ErrorMessage"]?.ToString();
        }

        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        model.ReturnUrl = returnUrl;
        var externalSchemes = await _signInManager.GetExternalAuthenticationSchemesAsync();
        model.ExternalLogins = externalSchemes.ToList();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            _logger.LogWarning("Failed login attempt: User not found for email {Email}", model.Email);
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không chính xác.");
            return View(model);
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Login rejected: Account for {Email} is deactivated", model.Email);
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ ban quản trị trường.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user.UserName ?? user.Email!,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            _logger.LogInformation("User {Email} logged in successfully.", model.Email);
            return await RedirectToUserRoleDestinationAsync(user, returnUrl);
        }

        if (result.IsLockedOut)
        {
            _logger.LogWarning("User account {Email} locked out.", model.Email);
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn tạm thời bị khóa do nhiều lần đăng nhập không thành công. Vui lòng thử lại sau.");
            return View(model);
        }

        if (result.RequiresTwoFactor)
        {
            ModelState.AddModelError(string.Empty, "Yêu cầu xác thực 2 bước (2FA). Vui lòng cấu hình thiết bị xác thực.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không chính xác. Vui lòng kiểm tra lại thông tin.");
        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExternalLogin(string provider, string? returnUrl = null)
    {
        var schemes = await _signInManager.GetExternalAuthenticationSchemesAsync();
        if (provider != "Google" || !schemes.Any(s => s.Name == provider))
        {
            TempData["ErrorMessage"] = "Dịch vụ đăng nhập ngoài hiện chưa khả dụng.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Account", new { returnUrl });
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return Challenge(properties, provider);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
    {
        if (remoteError != null)
        {
            _logger.LogError("Error from external provider: {RemoteError}", remoteError);
            TempData["ErrorMessage"] = $"Lỗi từ dịch vụ đăng nhập ngoài: {remoteError}";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null)
        {
            _logger.LogWarning("ExternalLoginCallback: Could not load external login info.");
            TempData["ErrorMessage"] = "Không thể lấy thông tin xác thực từ tài khoản Google. Vui lòng thử lại.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
        {
            _logger.LogWarning("ExternalLoginCallback: No email claim received from Google provider.");
            TempData["ErrorMessage"] = "Tài khoản Google của bạn không cung cấp địa chỉ email hợp lệ.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        // REQUIREMENT: Google accounts must match existing authorized SIMS users.
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            _logger.LogWarning("External login rejected: No SIMS account matched with email {Email}.", email);
            TempData["ErrorMessage"] = $"Tài khoản Google ({email}) chưa được cấp quyền trong hệ thống SIMS. Vui lòng sử dụng tài khoản trường cấp hoặc liên hệ Quản trị viên.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("External login rejected: SIMS user {Email} is inactive.", email);
            TempData["ErrorMessage"] = "Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ ban quản trị trường.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        // Link external login if not yet linked
        var userLogins = await _userManager.GetLoginsAsync(user);
        if (!userLogins.Any(l => l.LoginProvider == info.LoginProvider && l.ProviderKey == info.ProviderKey))
        {
            var addLoginResult = await _userManager.AddLoginAsync(user, info);
            if (!addLoginResult.Succeeded)
            {
                _logger.LogWarning("Could not link external login for {Email}.", email);
                TempData["ErrorMessage"] = "Không thể liên kết tài khoản Google. Vui lòng liên hệ quản trị viên.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }
        }

        var result = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = "Không thể đăng nhập với tài khoản này. Vui lòng kiểm tra trạng thái tài khoản.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }
        _logger.LogInformation("User {Email} logged in with Google provider.", email);

        return await RedirectToUserRoleDestinationAsync(user, returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        _logger.LogInformation("User logged out.");
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> ChangePassword()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is not { IsActive: true }) return Forbid();

        ViewData["HasLocalPassword"] = await _userManager.HasPasswordAsync(user);
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword([FromForm] ChangePasswordViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is not { IsActive: true } || !await _userManager.HasPasswordAsync(user)) return Forbid();
        if (!ModelState.IsValid) return View(model);

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (result.Succeeded)
        {
            await _signInManager.RefreshSignInAsync(user);
            TempData["SuccessMessage"] = "Đã đổi mật khẩu. Hãy dùng mật khẩu mới cho lần đăng nhập tiếp theo.";
            return RedirectToAction(nameof(ChangePassword));
        }

        foreach (var error in result.Errors)
        {
            switch (error.Code)
            {
                case nameof(IdentityErrorDescriber.PasswordMismatch):
                    ModelState.AddModelError(nameof(model.CurrentPassword), "Mật khẩu hiện tại không chính xác.");
                    break;
                case nameof(IdentityErrorDescriber.PasswordRequiresDigit):
                    ModelState.AddModelError(nameof(model.NewPassword), "Mật khẩu mới cần ít nhất một chữ số.");
                    break;
                case nameof(IdentityErrorDescriber.PasswordRequiresLower):
                    ModelState.AddModelError(nameof(model.NewPassword), "Mật khẩu mới cần ít nhất một chữ thường từ a đến z.");
                    break;
                default:
                    ModelState.AddModelError(string.Empty, "Không thể đổi mật khẩu. Vui lòng kiểm tra thông tin và thử lại.");
                    break;
            }
        }

        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword()
    {
        if (!CanShowLocalResetLink)
            return View("ForgotPasswordConfirmation");

        return View(new ForgotPasswordViewModel());
    }

    private bool CanShowLocalResetLink => _environment.IsDevelopment()
        && HttpContext.Connection.RemoteIpAddress is { } address && System.Net.IPAddress.IsLoopback(address);

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // No mail transport is configured. Never expose a reset token to a remote requester.
        if (CanShowLocalResetLink)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user is { IsActive: true })
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                ViewBag.ResetLink = Url.Action(nameof(ResetPassword), "Account", new { token, email = user.Email });
            }
        }

        return View("ForgotPasswordConfirmation", model.Email);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? token = null, string? email = null)
    {
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(email))
        {
            return BadRequest("Yêu cầu đặt lại mật khẩu không hợp lệ hoặc thiếu mã xác thực.");
        }

        var model = new ResetPasswordViewModel
        {
            Token = token,
            Email = email
        };

        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");
            return View(model);
        }

        var result = await _userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);
        if (result.Succeeded)
        {
            _logger.LogInformation("Password reset successfully for user {Email}", model.Email);
            TempData["SuccessMessage"] = "Mật khẩu đã được đặt lại thành công! Bạn có thể đăng nhập ngay bây giờ.";
            return RedirectToAction(nameof(Login));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task<IActionResult> RedirectToUserRoleDestinationAsync(AppUser user, string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && 
            Url.IsLocalUrl(returnUrl) && 
            !returnUrl.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase) &&
            !returnUrl.Contains("/Account/Logout", StringComparison.OrdinalIgnoreCase) &&
            !returnUrl.Contains("/Account/AccessDenied", StringComparison.OrdinalIgnoreCase))
        {
            return Redirect(returnUrl);
        }

        var roles = await _userManager.GetRolesAsync(user);

        if (roles.Contains("Administrator"))
        {
            return RedirectToAction("Index", "Admin");
        }

        if (roles.Contains("Faculty"))
        {
            return RedirectToAction("Index", "Faculty");
        }

        if (roles.Contains("Student"))
        {
            return RedirectToAction("Profile", "StudentPortal");
        }

        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(AccessDenied));
    }
}
