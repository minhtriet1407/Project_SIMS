using Microsoft.AspNetCore.Mvc;
using SIMS.Web.Models;
using System.Diagnostics;

namespace SIMS.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.IsInRole("Administrator"))
        {
            return RedirectToAction("Index", "Admin");
        }
        if (User.IsInRole("Faculty"))
        {
            return RedirectToAction("Index", "Faculty");
        }
        if (User.IsInRole("Student"))
        {
            return RedirectToAction("Profile", "StudentPortal");
        }

        return User.Identity?.IsAuthenticated == true
            ? RedirectToAction("AccessDenied", "Account")
            : RedirectToAction("Login", "Account");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
