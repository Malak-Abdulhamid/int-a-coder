using Microsoft.AspNetCore.Identity;

namespace LearningPlatform.Models.Platform;

public class Notification
{
    public int NotificationId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? TargetUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public IdentityUser User { get; set; } = null!;
}

public class AuditLog
{
    public int AuditLogId { get; set; }
    public string AdminUserId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public IdentityUser AdminUser { get; set; } = null!;
}

public class PlatformSetting
{
    public int SettingId { get; set; }
    public int TeacherSharePercent { get; set; } = 90;
    public int ProgressiveHoldDays { get; set; } = 7;
    public int FullyRecordedHoldHours { get; set; } = 24;
    public int CourseLifecycleMonths { get; set; } = 12;
    public bool RequireFirstLessonBeforeApproval { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
