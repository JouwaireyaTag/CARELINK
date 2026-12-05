using CARELINK.Data;
using CARELINK.Models;
using CARELINK.Services;
using CARELINK.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CARELINK.Controllers;

/// <summary>Patient home: /Patient/Dashboard (summary, pending requests, active access, recent activity).</summary>
[Authorize(Roles = AppRoles.Patient)]
public class PatientController(
    ApplicationDbContext db,
    AccessService access,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var userId = userManager.GetUserId(User)!;
        var patient = await access.GetPatientByUserAsync(userId);
        if (patient is null) return Forbid();

        var id = patient.PatientId;
        var requests = await access.GetPatientRequestsAsync(userId);

        var model = new PatientDashboardViewModel
        {
            Patient = patient,
            Conditions = await db.MedicalConditions.CountAsync(x => x.PatientId == id),
            Allergies = await db.Allergies.CountAsync(x => x.PatientId == id),
            Medications = await db.Medications.CountAsync(x => x.PatientId == id),
            Visits = await db.MedicalVisits.CountAsync(x => x.PatientId == id),
            Pending = requests.Where(r => r.Status == AccessRequestStatus.Pending).ToList(),
            ActiveAccess = requests.Where(r => r.AccessActive).ToList(),
        };

        // Recent activity = latest access requests + doctors who opened this file.
        var activity = requests
            .OrderByDescending(r => r.CreatedAt)
            .Take(5)
            .Select(r => new ActivityRow
            {
                Text = $"Access request from Dr. {r.DoctorName} ({r.Status})",
                WhenUtc = r.CreatedAt,
            })
            .ToList();

        var views = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == "Viewed medical history of " + id)
            .OrderByDescending(a => a.LoggedAt)
            .Take(5)
            .ToListAsync();

        var viewerIds = views.Select(v => v.UserId).Where(u => u != null).Distinct().ToList();
        var names = await db.DoctorProfiles.AsNoTracking()
            .Where(d => viewerIds.Contains(d.UserId))
            .ToDictionaryAsync(d => d.UserId, d => d.FullName);

        activity.AddRange(views.Select(v => new ActivityRow
        {
            Text = $"Dr. {(v.UserId != null && names.TryGetValue(v.UserId, out var n) ? n : "unknown")} viewed your file",
            WhenUtc = v.LoggedAt,
        }));

        model.Activity = activity.OrderByDescending(a => a.WhenUtc).Take(6).ToList();
        return View(model);
    }
}
