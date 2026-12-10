using System.Security.Claims;
using LearningPlatform.Data;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Shared;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class LayoutDataService : ILayoutDataService
{
    private readonly ApplicationDbContext _db;

    public LayoutDataService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<LayoutUserData> GetForUserAsync(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var fallbackName = user.Identity?.Name ?? "User";

        if (string.IsNullOrEmpty(userId))
            return new LayoutUserData(fallbackName, new List<NotificationItemViewModel>(), new SidebarCounts());

        string? displayName = null;
        string? avatarUrl = null;
        var pendingGrading = 0;
        var pendingApprovals = 0;
        var openComplaints = 0;
        var pendingRefunds = 0;

        if (user.IsInRole("Admin"))
        {
            displayName = await _db.Admins.AsNoTracking()
                .Where(a => a.UserId == userId)
                .Select(a => a.FirstName + " " + a.SecondName)
                .FirstOrDefaultAsync();

            pendingApprovals = await _db.Courses.AsNoTracking()
                .CountAsync(c => c.Status == "Pending");
            openComplaints = await _db.FeedbackTickets.AsNoTracking()
                .CountAsync(t => t.Status != "Resolved");
            pendingRefunds = await _db.RefundRequests.AsNoTracking()
                .CountAsync(r => r.Status == "Pending");
        }
        else if (user.IsInRole("Teacher"))
        {
            var teacher = await _db.Teachers.AsNoTracking()
                .Where(t => t.UserId == userId)
                .Select(t => new { t.TeacherId, FullName = t.FirstName + " " + t.SecondName, HasAvatar = t.ProfilePictureData != null && t.ProfilePictureData.Length > 0, AvatarLen = t.ProfilePictureData != null ? t.ProfilePictureData.Length : 0 })
                .FirstOrDefaultAsync();

            displayName = teacher?.FullName;
            if (teacher is { HasAvatar: true })
                avatarUrl = $"/Teachers/Avatar/{teacher.TeacherId}?v={teacher.AvatarLen}";

            if (teacher is not null)
            {
                var courseIds = await _db.Courses.AsNoTracking()
                    .Where(c => c.TeacherId == teacher.TeacherId)
                    .Select(c => c.CourseId)
                    .ToListAsync();

                if (courseIds.Count > 0)
                {
                    var pendingAssignments = await _db.AssignmentSubmissions.AsNoTracking()
                        .CountAsync(s => s.Status == "Submitted" && courseIds.Contains(s.Assignment.Lesson.Module.CourseId));

                    var pendingQuizzes = await _db.QuizAttemptAnswers.AsNoTracking()
                        .Where(a => a.WrittenQuestionId != null && a.MarksAwarded == null &&
                            ((a.Attempt.QuizModule != null && courseIds.Contains(a.Attempt.QuizModule.Module.CourseId)) ||
                             (a.Attempt.QuizLesson != null && courseIds.Contains(a.Attempt.QuizLesson.Lesson.Module.CourseId))))
                        .Select(a => a.AttemptId)
                        .Distinct()
                        .CountAsync();

                    pendingGrading = pendingAssignments + pendingQuizzes;
                }
            }
        }
        else if (user.IsInRole("Student"))
        {
            displayName = await _db.Students.AsNoTracking()
                .Where(s => s.UserId == userId)
                .Select(s => s.FirstName + " " + s.SecondName)
                .FirstOrDefaultAsync();
        }
        else if (user.IsInRole("Guardian"))
        {
            displayName = await _db.Guardians.AsNoTracking()
                .Where(g => g.UserId == userId)
                .Select(g => g.FirstName + " " + g.SecondName)
                .FirstOrDefaultAsync();
        }
        else if (user.IsInRole("TeachingAssistant"))
        {
            displayName = await _db.TeachingAssistants.AsNoTracking()
                .Where(ta => ta.UserId == userId)
                .Select(ta => ta.FirstName + " " + ta.SecondName)
                .FirstOrDefaultAsync();
        }

        var unreadNotifications = await _db.Notifications.AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead);

        var rawNotifications = await _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(10)
            .ToListAsync();

        var notifications = rawNotifications.Select(n => new NotificationItemViewModel
        {
            Id = n.NotificationId,
            Title = n.Title,
            Message = n.Message,
            TimeAgo = FormatTimeAgo(n.CreatedAt),
            IsRead = n.IsRead,
            TargetUrl = n.TargetUrl
        }).ToList();

        var counts = new SidebarCounts(
            UnreadNotifications: unreadNotifications,
            PendingGrading: pendingGrading,
            PendingApprovals: pendingApprovals,
            OpenComplaints: openComplaints,
            PendingRefunds: pendingRefunds);

        return new LayoutUserData(string.IsNullOrWhiteSpace(displayName) ? fallbackName : displayName, notifications, counts, avatarUrl);
    }

    private static string FormatTimeAgo(DateTime utcTime)
    {
        var diff = DateTime.UtcNow - utcTime;
        if (diff.TotalMinutes < 1) return "Just now";
        if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} min ago";
        if (diff.TotalHours < 24) return $"{(int)diff.TotalHours} h ago";
        if (diff.TotalDays < 7) return $"{(int)diff.TotalDays} d ago";
        return utcTime.ToString("dd MMM yyyy");
    }
}
