using CARELINK.Models;
using CARELINK.Services;
using CARELINK.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CARELINK.Controllers;

/// <summary>Doctor home: /Doctor/Dashboard. Searching and requesting access live in AccessRequestController.</summary>
[Authorize(Roles = AppRoles.Doctor)]
public class DoctorController(
    AccessService access,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var userId = userManager.GetUserId(User)!;
        var doctor = await access.GetDoctorAsync(userId);
        if (doctor is null) return Forbid();

        // Not approved yet: same waiting page as the rest of the doctor area.
        if (!doctor.IsApproved) return View("~/Views/AccessRequest/PendingApproval.cshtml", doctor);

        var requests = await access.GetDoctorRequestsAsync(userId);
        return View(new DoctorDashboardViewModel
        {
            Doctor = doctor,
            TotalRequests = requests.Count,
            PendingRequests = requests.Count(r => r.Status == AccessRequestStatus.Pending),
            WaitingForCode = requests.Count(r => r.WaitingForCode),
            ActiveAccess = requests.Count(r => r.AccessActive),
            Recent = requests.OrderByDescending(r => r.CreatedAt).Take(6).ToList(),
        });
    }
}
