using System.ComponentModel.DataAnnotations;
using LearningPlatform.ViewModels.Shared;

namespace LearningPlatform.ViewModels.Admin;

public class AdminUserRowViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "Student"; // Student | Teacher | TeachingAssistant | Guardian | Admin
    public bool IsVerified { get; set; }
    public DateTime JoinedAt { get; set; }
}

public class AdminUsersListViewModel
{
    public string? RoleFilter { get; set; } = "All";
    public string? SearchQuery { get; set; }
    public List<AdminUserRowViewModel> Users { get; set; } = new();
}

public class AdminUserDetailsViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Role { get; set; } = "Student";
    public bool IsVerified { get; set; }
    public DateTime JoinedAt { get; set; }
    public string SummaryNote { get; set; } = string.Empty;
}

public class AdminNotificationsViewModel
{
    public int UnreadCount { get; set; }
    public List<NotificationItemViewModel> Notifications { get; set; } = new();
}

public class AdminSettingsViewModel
{
    [Range(1, 100)]
    [Display(Name = "Teacher revenue share (%)")]
    public int TeacherSharePercent { get; set; } = 90;

    [Range(1, 90)]
    [Display(Name = "Progressive module hold (days)")]
    public int ProgressiveHoldDays { get; set; } = 7;

    [Range(1, 168)]
    [Display(Name = "Fully Recorded module hold (hours)")]
    public int FullyRecordedHoldHours { get; set; } = 24;

    [Range(1, 60)]
    [Display(Name = "Course lifecycle duration (months)")]
    public int CourseLifecycleMonths { get; set; } = 12;

    [Display(Name = "Require at least the first lesson prepared before paid-course approval (UC-13)")]
    public bool RequireFirstLessonBeforeApproval { get; set; } = true;
}
