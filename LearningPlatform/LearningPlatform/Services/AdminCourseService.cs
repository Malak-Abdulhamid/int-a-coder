using LearningPlatform.Data;
using LearningPlatform.Models.Platform;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class AdminCourseService : IAdminCourseService
{
    private readonly ApplicationDbContext _db;

    public AdminCourseService(ApplicationDbContext db) => _db = db;

    public async Task<AdminDashboardViewModel> GetDashboardAsync()
    {
        var pendingCourses = await GetPendingCoursesListAsync();
        var openComplaints = await _db.FeedbackTickets.AsNoTracking().CountAsync(t => t.Status != "Resolved");
        var pendingRefunds = await _db.RefundRequests.AsNoTracking().CountAsync(r => r.Status == "Pending");
        var flaggedReviews = await _db.FeedbackTickets.AsNoTracking().CountAsync(t => t.Type == "ReviewDispute" && t.Status != "Resolved");

        var sharePct = await _db.PlatformSettings.AsNoTracking().Select(s => (int?)s.TeacherSharePercent).FirstOrDefaultAsync() ?? 90;
        var approvedTxs = await _db.PaymentTransactions.AsNoTracking().Where(p => p.Status == "Approved").ToListAsync();
        var now = DateTime.UtcNow;

        var totalRevenue = approvedTxs.Sum(p => p.Amount);
        var availTeacher = approvedTxs.Where(p => p.HoldExpires == null || p.HoldExpires <= now).Sum(p => p.Amount * sharePct / 100m);
        var heldTeacher = approvedTxs.Where(p => p.HoldExpires != null && p.HoldExpires > now).Sum(p => p.Amount * sharePct / 100m);

        var recentComplaints = await _db.FeedbackTickets.AsNoTracking()
            .Include(t => t.SubmitterStudent)
            .Include(t => t.SubmitterTeacher)
            .Include(t => t.TargetTeacher)
            .Include(t => t.TargetAssistant)
            .OrderByDescending(t => t.CreatedAt)
            .Take(5)
            .Select(t => new AdminComplaintItemViewModel
            {
                TicketId = t.TicketId,
                Type = t.Type,
                SubmitterName = t.SubmitterStudent != null
                    ? t.SubmitterStudent.FirstName + " " + t.SubmitterStudent.SecondName
                    : t.SubmitterTeacher != null
                        ? t.SubmitterTeacher.FirstName + " " + t.SubmitterTeacher.SecondName
                        : "User",
                TargetPersonName = t.TargetTeacher != null
                    ? t.TargetTeacher.FirstName + " " + t.TargetTeacher.SecondName
                    : t.TargetAssistant != null
                        ? t.TargetAssistant.FirstName + " " + t.TargetAssistant.SecondName
                        : null,
                Description = t.Description,
                Status = t.Status,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync();

        return new AdminDashboardViewModel
        {
            PendingCoursesCount = pendingCourses.Count,
            OpenComplaintsCount = openComplaints,
            PendingRefundsCount = pendingRefunds,
            FlaggedReviewsCount = flaggedReviews,
            PlatformRevenueEgp = totalRevenue,
            AvailableTeacherFundsEgp = availTeacher,
            HeldTeacherFundsEgp = heldTeacher,
            PendingCourses = pendingCourses.Take(5).ToList(),
            RecentComplaints = recentComplaints
        };
    }

    public async Task<PaidCourseApprovalQueueViewModel> GetApprovalQueueAsync()
        => new() { Courses = await GetPendingCoursesListAsync() };

    public async Task<CourseApprovalReviewViewModel?> GetApprovalReviewAsync(int courseId)
    {
        var c = await _db.Courses.AsNoTracking()
            .Include(x => x.Teacher)
            .Include(x => x.Modules).ThenInclude(m => m.Lessons)
            .Include(x => x.Modules).ThenInclude(m => m.QuizModule)
            .FirstOrDefaultAsync(x => x.CourseId == courseId);

        if (c is null) return null;

        return new CourseApprovalReviewViewModel
        {
            CourseId = c.CourseId,
            CourseName = c.Name,
            TeacherName = $"{c.Teacher.FirstName} {c.Teacher.SecondName}",
            Grade = c.Grade,
            Term = c.Term,
            Status = c.Status,
            HasFirstLessonPrepared = c.Modules.Any(m => m.Lessons.Any()),
            AllModulesHaveMandatoryQuiz = c.Modules.Any() && c.Modules.All(m => m.QuizModule is not null),
            TeacherAcknowledgementAccepted = true,
            Modules = c.Modules.OrderBy(m => m.ModuleOrder).Select(m => new AdminModulePricingItemViewModel
            {
                ModuleId = m.ModuleId,
                Name = $"Module {m.ModuleOrder} · {m.Name}",
                ReleaseType = m.ReleaseType,
                PriceEgp = m.Price,
                LessonCount = m.Lessons.Count,
                HasMandatoryQuiz = m.QuizModule is not null
            }).ToList()
        };
    }

    public async Task<ServiceResult> ApproveCourseAsync(string adminUserId, int courseId)
    {
        var c = await _db.Courses
            .Include(x => x.Teacher)
            .Include(x => x.Modules).ThenInclude(m => m.Lessons)
            .Include(x => x.Modules).ThenInclude(m => m.QuizModule)
            .FirstOrDefaultAsync(x => x.CourseId == courseId);

        if (c is null) return new(false, "Course not found.");

        if (!c.Modules.Any(m => m.Lessons.Any()))
            return new(false, "Cannot approve: at least the first lesson must be prepared (UC-13).");
        if (!c.Modules.Any() || !c.Modules.All(m => m.QuizModule is not null))
            return new(false, "Cannot approve: every module must have a mandatory quiz (BR-07).");

        c.Status = "Approved";
        c.LifeCycleStartDate = DateTime.UtcNow;

        _db.Notifications.Add(new Notification
        {
            UserId = c.Teacher.UserId,
            Title = "Course approved",
            Message = $"Your course \"{c.Name}\" has been approved and is now live.",
            TargetUrl = $"/Teacher/Courses/Manage/{c.CourseId}",
            CreatedAt = DateTime.UtcNow
        });

        _db.AuditLogs.Add(new AuditLog
        {
            AdminUserId = adminUserId,
            Action = "ApproveCourse",
            EntityName = "Course",
            EntityId = c.CourseId.ToString(),
            Details = $"Approved course \"{c.Name}\".",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return new(true);
    }

    public async Task<CourseRejectionViewModel?> GetRejectCourseAsync(int courseId)
    {
        var c = await _db.Courses.AsNoTracking()
            .Include(x => x.Teacher)
            .FirstOrDefaultAsync(x => x.CourseId == courseId);
        if (c is null) return null;

        return new CourseRejectionViewModel
        {
            CourseId = c.CourseId,
            CourseName = c.Name,
            TeacherName = $"{c.Teacher.FirstName} {c.Teacher.SecondName}"
        };
    }

    public async Task<ServiceResult> RejectCourseAsync(string adminUserId, CourseRejectionViewModel model)
    {
        var c = await _db.Courses.Include(x => x.Teacher).FirstOrDefaultAsync(x => x.CourseId == model.CourseId);
        if (c is null) return new(false, "Course not found.");

        c.Status = "Rejected";

        _db.Notifications.Add(new Notification
        {
            UserId = c.Teacher.UserId,
            Title = "Course requires revisions",
            Message = $"\"{c.Name}\" was rejected: {model.PrimaryReason}. {model.DetailedFeedback}",
            TargetUrl = $"/Teacher/Courses/Manage/{c.CourseId}",
            CreatedAt = DateTime.UtcNow
        });

        _db.AuditLogs.Add(new AuditLog
        {
            AdminUserId = adminUserId,
            Action = "RejectCourse",
            EntityName = "Course",
            EntityId = c.CourseId.ToString(),
            Details = $"Rejected \"{c.Name}\": {model.PrimaryReason}",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return new(true);
    }

    public async Task<AdminCoursesLifecycleViewModel> GetCoursesLifecycleAsync(string? statusFilter)
    {
        var filter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;
        var lifecycleMonths = await _db.PlatformSettings.AsNoTracking()
            .Select(s => (int?)s.CourseLifecycleMonths).FirstOrDefaultAsync() ?? 12;

        var q = _db.Courses.AsNoTracking()
            .Include(c => c.Teacher)
            .Include(c => c.Enrollments)
            .AsQueryable();

        if (!string.Equals(filter, "All", StringComparison.OrdinalIgnoreCase))
            q = q.Where(c => c.Status == filter);

        var courses = await q.OrderByDescending(c => c.CreatedAt).ToListAsync();
        var now = DateTime.UtcNow;

        return new AdminCoursesLifecycleViewModel
        {
            StatusFilter = filter,
            Courses = courses.Select(c =>
            {
                DateTime? ends = c.LifeCycleStartDate?.AddMonths(lifecycleMonths);
                int? daysRem = ends.HasValue ? Math.Max(0, (int)(ends.Value - now).TotalDays) : null;
                return new AdminCourseLifecycleItemViewModel
                {
                    CourseId = c.CourseId,
                    Name = c.Name,
                    TeacherName = $"{c.Teacher.FirstName} {c.Teacher.SecondName}",
                    Grade = c.Grade,
                    Term = c.Term,
                    Status = c.Status,
                    CreatedAt = c.CreatedAt,
                    LifeCycleStartDate = c.LifeCycleStartDate,
                    LifecycleEndsAt = ends,
                    DaysRemaining = daysRem,
                    EnrolledCount = c.Enrollments.Count
                };
            }).ToList()
        };
    }

    public async Task<ServiceResult> ArchiveCourseAsync(string adminUserId, int courseId)
    {
        var c = await _db.Courses.FirstOrDefaultAsync(x => x.CourseId == courseId);
        if (c is null) return new(false, "Course not found.");

        c.Status = "Archived";
        _db.AuditLogs.Add(new AuditLog
        {
            AdminUserId = adminUserId,
            Action = "ArchiveCourse",
            EntityName = "Course",
            EntityId = c.CourseId.ToString(),
            Details = $"Archived course \"{c.Name}\".",
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        return new(true);
    }

    public async Task<ServiceResult> DeleteCourseAsync(string adminUserId, int courseId)
    {
        var c = await _db.Courses
            .Include(x => x.Enrollments)
            .Include(x => x.PaymentTransactions)
            .Include(x => x.CourseReviews)
            .Include(x => x.Modules)
            .FirstOrDefaultAsync(x => x.CourseId == courseId);

        if (c is null) return new(false, "Course not found.");

        // FR-LIFECYCLE-04: preserve historical academic & financial records
        var hasHistory = c.Enrollments.Any() || c.PaymentTransactions.Any() || c.CourseReviews.Any();
        if (hasHistory)
        {
            c.Status = "Archived";
            _db.AuditLogs.Add(new AuditLog
            {
                AdminUserId = adminUserId,
                Action = "ArchiveInsteadOfDeleteCourse",
                EntityName = "Course",
                EntityId = c.CourseId.ToString(),
                Details = $"Course \"{c.Name}\" has historical records; archived instead of hard-deleted (FR-LIFECYCLE-04).",
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            return new(true, "Course has historical enrollments/payments/reviews and was Archived to preserve records (FR-LIFECYCLE-04).");
        }

        _db.Modules.RemoveRange(c.Modules);
        _db.Courses.Remove(c);
        _db.AuditLogs.Add(new AuditLog
        {
            AdminUserId = adminUserId,
            Action = "DeleteCourse",
            EntityName = "Course",
            EntityId = courseId.ToString(),
            Details = $"Deleted course \"{c.Name}\" (no dependent historical records).",
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        return new(true);
    }

    private async Task<List<PaidCourseApprovalItemViewModel>> GetPendingCoursesListAsync()
    {
        var list = await _db.Courses.AsNoTracking()
            .Where(c => c.Status == "Pending")
            .Include(c => c.Teacher)
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync();

        return list.Select(c => new PaidCourseApprovalItemViewModel
        {
            CourseId = c.CourseId,
            CourseName = c.Name,
            TeacherName = $"{c.Teacher.FirstName} {c.Teacher.SecondName}",
            Grade = c.Grade,
            Term = c.Term,
            MinModulePriceEgp = c.Modules.Where(m => m.Price > 0).Select(m => m.Price).DefaultIfEmpty(0).Min(),
            HasFirstLessonPrepared = c.Modules.Any(m => m.Lessons.Any()),
            TeacherAcknowledgementAccepted = true,
            Status = c.Status,
            SubmittedAt = c.CreatedAt
        }).ToList();
    }
}
