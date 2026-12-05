using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using CARELINK.Models;

namespace CARELINK.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        // Signed-in users go straight to their own dashboard.
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole(AppRoles.Admin)) return RedirectToAction("Dashboard", "Admin");
            if (User.IsInRole(AppRoles.Doctor)) return RedirectToAction("Dashboard", "Doctor");
            if (User.IsInRole(AppRoles.Patient)) return RedirectToAction("Dashboard", "Patient");
        }
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
