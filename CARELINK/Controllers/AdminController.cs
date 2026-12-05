using CARELINK.Data;
using CARELINK.Models;
using CARELINK.Services;
using CARELINK.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CARELINK.Controllers;

/// <summary>
/// Doctor verification. (Users / Roles / Audit Logs pages of the admin dashboard
/// belong to other team members and can be added to this controller.)
/// </summary>
[Authorize(Roles = AppRoles.Admin)]
public class AdminController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    AuditService audit) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var now = DateTimeOffset.UtcNow;
        var nowUtc = DateTime.UtcNow;

        var pending = await db.DoctorProfiles.AsNoTracking()
            .Where(d => !d.IsApproved && (d.User!.LockoutEnd == null || d.User.LockoutEnd <= now))
            .OrderBy(d => d.DoctorId)
            .Select(d => new PendingDoctorRow
            {
                DoctorId = d.DoctorId,
                FullName = d.FullName,
                Email = d.User!.Email,
                Specialty = d.Specialty,
                LicenseNumber = d.LicenseNumber,
                IsApproved = d.IsApproved,
            })
            .ToListAsync();

        var model = new AdminDashboardViewModel
        {
            Users = await db.Users.CountAsync(),
            PendingDoctors = pending.Count,
            ActiveGrants = await db.AccessGrants.CountAsync(g => g.IsUsed && g.AccessExpiresAt > nowUtc),
            AuditEntries = await db.AuditLogs.CountAsync(),
            Pending = pending.Take(5).ToList(),
            LatestLogs = await audit.GetRecentLogsAsync(5),
        };

        ViewData["PendingCount"] = model.PendingDoctors;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Users()
    {
        var now = DateTimeOffset.UtcNow;
        var users = await db.Users.AsNoTracking().OrderBy(u => u.Id).ToListAsync();

        var patientNames = await db.PatientProfiles.AsNoTracking().ToDictionaryAsync(p => p.UserId, p => p.FullName);
        var doctorNames = await db.DoctorProfiles.AsNoTracking().ToDictionaryAsync(d => d.UserId, d => d.FullName);

        string? NameOf(ApplicationUser u) =>
            patientNames.TryGetValue(u.Id, out var pn) ? pn :
            doctorNames.TryGetValue(u.Id, out var dn) ? dn : null;

        var rows = users.Select(u => new UserRow
        {
            UserId = u.Id,
            Email = u.Email,
            Role = u.Role,
            DisplayName = NameOf(u),
            IsBlocked = u.LockoutEnd != null && u.LockoutEnd > now.AddYears(1),
        }).ToList();

        return View(new AdminUsersViewModel
        {
            Users = rows,
            Patients = rows.Count(r => r.Role == AppRoles.Patient),
            Doctors = rows.Count(r => r.Role == AppRoles.Doctor),
            Admins = rows.Count(r => r.Role == AppRoles.Admin),
        });
    }

    [HttpPost]
    public async Task<IActionResult> SetBlocked(string userId, bool blocked)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return NotFound();

        if (user.Id == userManager.GetUserId(User) || user.Role == AppRoles.Admin)
        {
            TempData["Error"] = "Admin accounts cannot be blocked from here.";
            return RedirectToAction(nameof(Users));
        }

        await userManager.SetLockoutEnabledAsync(user, true);
        await userManager.SetLockoutEndDateAsync(user, blocked ? DateTimeOffset.MaxValue : null);
        // Ends any session the user already has.
        await userManager.UpdateSecurityStampAsync(user);

        await audit.LogAsync(userManager.GetUserId(User), $"{(blocked ? "Blocked" : "Unblocked")} user {user.Id}");
        TempData["Message"] = $"{user.Email} was {(blocked ? "blocked" : "unblocked")}.";
        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public async Task<IActionResult> Doctors()
    {
        var now = DateTimeOffset.UtcNow;
        var rows = await db.DoctorProfiles.AsNoTracking()
            // Rejected doctors are locked out permanently, so they drop off the list.
            .Where(d => d.User!.LockoutEnd == null || d.User.LockoutEnd <= now)
            .OrderBy(d => d.DoctorId)
            .Select(d => new PendingDoctorRow
            {
                DoctorId = d.DoctorId,
                FullName = d.FullName,
                Email = d.User!.Email,
                Specialty = d.Specialty,
                LicenseNumber = d.LicenseNumber,
                IsApproved = d.IsApproved,
            })
            .ToListAsync();

        var model = new AdminDoctorsViewModel
        {
            Pending = rows.Where(r => !r.IsApproved).ToList(),
            Approved = rows.Where(r => r.IsApproved).ToList(),
        };
        ViewData["PendingCount"] = model.Pending.Count;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> ApproveDoctor(string doctorId)
    {
        var doctor = await db.DoctorProfiles.FirstOrDefaultAsync(d => d.DoctorId == doctorId);
        if (doctor is null) return NotFound();

        if (!doctor.IsApproved)
        {
            doctor.IsApproved = true;
            await db.SaveChangesAsync();
            await audit.LogAsync(userManager.GetUserId(User), $"Approved doctor {doctor.DoctorId}");
        }

        TempData["Message"] = $"{doctor.FullName} ({doctor.DoctorId}) is approved.";
        return RedirectToAction(nameof(Doctors));
    }

    [HttpPost]
    public async Task<IActionResult> RejectDoctor(string doctorId)
    {
        var doctor = await db.DoctorProfiles.Include(d => d.User).FirstOrDefaultAsync(d => d.DoctorId == doctorId);
        if (doctor?.User is null) return NotFound();

        // Keep the row (audit history points to it) but block the account for good
        // and end any session it already has.
        doctor.IsApproved = false;
        await db.SaveChangesAsync();
        await userManager.SetLockoutEnabledAsync(doctor.User, true);
        await userManager.SetLockoutEndDateAsync(doctor.User, DateTimeOffset.MaxValue);
        await userManager.UpdateSecurityStampAsync(doctor.User);

        await audit.LogAsync(userManager.GetUserId(User), $"Rejected doctor {doctor.DoctorId}");
        TempData["Message"] = $"{doctor.FullName} ({doctor.DoctorId}) was rejected and the account is blocked.";
        return RedirectToAction(nameof(Doctors));
    }
}
