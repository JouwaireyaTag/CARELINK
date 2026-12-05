using CARELINK.Models;

namespace CARELINK.ViewModels;

/// <summary>One line of "Recent Activity" on a dashboard.</summary>
public class ActivityRow
{
    public string Text { get; set; } = string.Empty;
    public DateTime WhenUtc { get; set; }
}

public class PatientDashboardViewModel
{
    public PatientProfile Patient { get; set; } = null!;
    public int Conditions { get; set; }
    public int Allergies { get; set; }
    public int Medications { get; set; }
    public int Visits { get; set; }

    public List<AccessRequestRow> Pending { get; set; } = [];
    public List<AccessRequestRow> ActiveAccess { get; set; } = [];
    public List<ActivityRow> Activity { get; set; } = [];
}

public class DoctorDashboardViewModel
{
    public DoctorProfile Doctor { get; set; } = null!;
    public int PendingRequests { get; set; }
    public int WaitingForCode { get; set; }
    public int ActiveAccess { get; set; }
    public int TotalRequests { get; set; }
    public List<AccessRequestRow> Recent { get; set; } = [];
}

public class AdminDashboardViewModel
{
    public int Users { get; set; }
    public int PendingDoctors { get; set; }
    public int ActiveGrants { get; set; }
    public int AuditEntries { get; set; }
    public List<PendingDoctorRow> Pending { get; set; } = [];
    public List<AuditLog> LatestLogs { get; set; } = [];
}

public class UserRow
{
    public string UserId { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Role { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public bool IsBlocked { get; set; }
}

public class AdminUsersViewModel
{
    public List<UserRow> Users { get; set; } = [];
    public int Patients { get; set; }
    public int Doctors { get; set; }
    public int Admins { get; set; }
}
