using LearningPlatform.Data;
using LearningPlatform.Models.Operations;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Shared;
using LearningPlatform.ViewModels.Teacher;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class TeacherAnalyticsAndAccountService : ITeacherAnalyticsAndAccountService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public TeacherAnalyticsAndAccountService(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<TeacherStudentsViewModel> GetStudentsAsync(string userId, string? search)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new TeacherStudentsViewModel { SearchQuery = search };

        var enrollments = await _db.Enrollments.AsNoTracking()
            .Where(e => e.Course.TeacherId == teacher.TeacherId && e.AccessStatus)
            .Include(e => e.Student)
            .Include(e => e.Course).ThenInclude(c => c.Modules).ThenInclude(m => m.Lessons)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            enrollments = enrollments.Where(e =>
                (e.Student.FirstName + " " + e.Student.SecondName).Contains(q, StringComparison.OrdinalIgnoreCase) ||
                e.Course.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var rows = new List<TeacherStudentRowViewModel>();
        foreach (var e in enrollments)
        {
            var lessonIds = e.Course.Modules.SelectMany(m => m.Lessons).Select(l => l.LessonId).ToList();
            var done = lessonIds.Count > 0
                ? await _db.LessonProgresses.AsNoTracking().CountAsync(lp => lp.StudentId == e.StudentId && lessonIds.Contains(lp.LessonId) && lp.VideoCompleted)
                : 0;
            var pct = lessonIds.Count > 0 ? Math.Round(done * 100.0 / lessonIds.Count, 0) : 0;

            var lastAccess = await _db.LessonProgresses.AsNoTracking()
                .Where(lp => lp.StudentId == e.StudentId && lessonIds.Contains(lp.LessonId))
                .OrderByDescending(lp => lp.LastAccessed)
                .Select(lp => (DateTime?)lp.LastAccessed)
                .FirstOrDefaultAsync() ?? e.Date;

            rows.Add(new TeacherStudentRowViewModel
            {
                StudentId = e.StudentId,
                StudentName = $"{e.Student.FirstName} {e.Student.SecondName}",
                Grade = e.Student.StudyYear,
                CourseName = e.Course.Name,
                ProgressPercent = pct,
                AverageScorePercent = 0,
                LastActiveAt = lastAccess
            });
        }

        return new TeacherStudentsViewModel { SearchQuery = search, Students = rows };
    }

    public async Task<StudentPerformanceViewModel?> GetStudentPerformanceAsync(string userId, int studentId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;

        var enrollment = await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == studentId && e.Course.TeacherId == teacher.TeacherId && e.AccessStatus)
            .Include(e => e.Student)
            .Include(e => e.Course).ThenInclude(c => c.Modules).ThenInclude(m => m.Lessons)
            .FirstOrDefaultAsync();

        if (enrollment is null) return null;

        var ownedCourseIds = await _db.Courses.AsNoTracking()
            .Where(c => c.TeacherId == teacher.TeacherId)
            .Select(c => c.CourseId)
            .ToListAsync();

        var lessonIds = enrollment.Course.Modules.SelectMany(m => m.Lessons).Select(l => l.LessonId).ToList();
        var completedLessons = lessonIds.Count > 0
            ? await _db.LessonProgresses.AsNoTracking().CountAsync(lp => lp.StudentId == studentId && lessonIds.Contains(lp.LessonId) && lp.VideoCompleted)
            : 0;

        var records = new List<StudentPerformanceRecordViewModel>();

        var attempts = await _db.QuizAttempts.AsNoTracking()
            .Where(a => a.StudentId == studentId &&
                ((a.QuizModule != null && ownedCourseIds.Contains(a.QuizModule.Module.CourseId)) ||
                 (a.QuizLesson != null && ownedCourseIds.Contains(a.QuizLesson.Lesson.Module.CourseId))))
            .Include(a => a.QuizModule)
            .Include(a => a.QuizLesson)
            .Include(a => a.Answers)
            .ToListAsync();

        foreach (var a in attempts)
        {
            var isMod = a.QuizModuleId.HasValue;
            var pending = a.Answers.Any(x => x.WrittenQuestionId.HasValue && !x.MarksAwarded.HasValue);
            records.Add(new StudentPerformanceRecordViewModel
            {
                AssessmentTitle = isMod ? a.QuizModule!.Title : a.QuizLesson!.Title,
                Type = isMod ? "Module Quiz" : "Lesson Quiz",
                Grade = pending ? null : a.Grade,
                MaxGrade = isMod ? a.QuizModule!.TotalMarks : a.QuizLesson!.TotalMarks,
                Status = pending ? "Submitted" : "Graded",
                SubmittedAt = a.SubmittedAt ?? a.StartedAt
            });
        }

        var subs = await _db.AssignmentSubmissions.AsNoTracking()
            .Where(s => s.StudentId == studentId && ownedCourseIds.Contains(s.Assignment.Lesson.Module.CourseId))
            .Include(s => s.Assignment)
            .ToListAsync();

        foreach (var s in subs)
        {
            records.Add(new StudentPerformanceRecordViewModel
            {
                AssessmentTitle = s.Assignment.Title,
                Type = "Assignment",
                Grade = s.Grade,
                MaxGrade = s.Assignment.MaxGrade,
                Status = s.Status,
                SubmittedAt = s.SubmittedAt
            });
        }

        var graded = records.Where(r => r.Status == "Graded" && r.Grade.HasValue && r.MaxGrade > 0).ToList();
        var avgScore = graded.Count > 0 ? Math.Round(graded.Average(r => (double)(r.Grade!.Value * 100m / r.MaxGrade)), 0) : 0;

        return new StudentPerformanceViewModel
        {
            StudentId = studentId,
            StudentName = $"{enrollment.Student.FirstName} {enrollment.Student.SecondName}",
            Grade = enrollment.Student.StudyYear,
            CourseName = enrollment.Course.Name,
            CompletedLessons = completedLessons,
            TotalLessons = lessonIds.Count,
            ProgressPercent = lessonIds.Count > 0 ? Math.Round(completedLessons * 100.0 / lessonIds.Count, 0) : 0,
            AverageScorePercent = avgScore,
            Assessments = records.OrderByDescending(r => r.SubmittedAt).ToList()
        };
    }

    public async Task<CourseAnalyticsViewModel?> GetCourseAnalyticsAsync(string userId, int? courseId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;

        var course = await _db.Courses.AsNoTracking()
            .Where(c => c.TeacherId == teacher.TeacherId && (!courseId.HasValue || c.CourseId == courseId.Value))
            .Include(c => c.Enrollments)
            .Include(c => c.CourseReviews.Where(r => r.Status == "Not Hidden"))
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        if (course is null)
            return new CourseAnalyticsViewModel { CourseName = "No courses yet" };

        var enrolledCount = course.Enrollments.Count;
        var modStats = new List<ModuleCompletionStatViewModel>();
        foreach (var m in course.Modules.OrderBy(x => x.ModuleOrder))
        {
            var lIds = m.Lessons.Select(l => l.LessonId).ToList();
            double compPct = 0;
            if (enrolledCount > 0 && lIds.Count > 0)
            {
                var doneRows = await _db.LessonProgresses.AsNoTracking()
                    .CountAsync(lp => lIds.Contains(lp.LessonId) && lp.VideoCompleted);
                compPct = Math.Min(100, Math.Round(doneRows * 100.0 / (enrolledCount * lIds.Count), 0));
            }

            modStats.Add(new ModuleCompletionStatViewModel
            {
                ModuleName = $"Module {m.ModuleOrder} · {m.Name}",
                CompletionPercent = compPct,
                AvgQuizScorePercent = 0
            });
        }

        return new CourseAnalyticsViewModel
        {
            CourseId = course.CourseId,
            CourseName = course.Name,
            TotalEnrolled = enrolledCount,
            CompletionRatePercent = modStats.Count > 0 ? Math.Round(modStats.Average(m => m.CompletionPercent), 0) : 0,
            AvgQuizScorePercent = 0,
            AverageRating = course.CourseReviews.Count > 0 ? Math.Round(course.CourseReviews.Average(r => r.RatingValue), 1) : 0,
            Modules = modStats
        };
    }

    public async Task<TeacherReviewsViewModel> GetReviewsAsync(string userId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new TeacherReviewsViewModel();

        var reviews = await _db.CourseReviews.AsNoTracking()
            .Where(r => r.Course.TeacherId == teacher.TeacherId)
            .Include(r => r.Course)
            .Include(r => r.Student)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return new TeacherReviewsViewModel
        {
            AverageRating = reviews.Count > 0 ? Math.Round(reviews.Average(r => r.RatingValue), 1) : 0,
            TotalReviews = reviews.Count,
            Reviews = reviews.Select(r => new TeacherReviewItemViewModel
            {
                ReviewId = r.ReviewId,
                CourseName = r.Course.Name,
                StudentName = $"{r.Student.FirstName} {r.Student.SecondName[..1]}.",
                RatingValue = r.RatingValue,
                WrittenReview = r.WrittenReview,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            }).ToList()
        };
    }

    public async Task<ServiceResult> ReportReviewDisputeAsync(string userId, int reviewId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        var review = await _db.CourseReviews.AsNoTracking()
            .Include(r => r.Course)
            .FirstOrDefaultAsync(r => r.ReviewId == reviewId && r.Course.TeacherId == teacher.TeacherId);
        if (review is null) return new(false, "Review not found or access denied.");

        _db.FeedbackTickets.Add(new FeedbackTicket
        {
            SubmitterTeacherId = teacher.TeacherId,
            TargetRole = "Admin",
            Type = "ReviewDispute",
            Description = $"Disputed Review #{review.ReviewId} on course \"{review.Course.Name}\".",
            Status = "In Review",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return new(true);
    }

    public async Task<TeacherEarningsViewModel> GetEarningsAsync(string userId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        var sharePct = await _db.PlatformSettings.AsNoTracking().Select(s => (int?)s.TeacherSharePercent).FirstOrDefaultAsync() ?? 90;
        if (teacher is null) return new TeacherEarningsViewModel { TeacherSharePercent = sharePct };

        var txs = await _db.PaymentTransactions.AsNoTracking()
            .Where(p => p.TeacherId == teacher.TeacherId)
            .Include(p => p.Student)
            .Include(p => p.Course)
            .Include(p => p.Module)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        var now = DateTime.UtcNow;
        var approved = txs.Where(p => p.Status == "Approved").ToList();
        var available = approved.Where(p => p.HoldExpires == null || p.HoldExpires <= now).Sum(p => p.Amount * sharePct / 100m);
        var onHold = approved.Where(p => p.HoldExpires != null && p.HoldExpires > now).Sum(p => p.Amount * sharePct / 100m);

        return new TeacherEarningsViewModel
        {
            AvailableBalanceEgp = available,
            OnHoldBalanceEgp = onHold,
            TotalEarnedEgp = available + onHold,
            TeacherSharePercent = sharePct,
            Transactions = txs.Select(p => new TeacherTransactionItemViewModel
            {
                PaymentId = p.PaymentId,
                StudentName = $"{p.Student.FirstName} {p.Student.SecondName}",
                CourseName = p.Course.Name,
                ModuleName = $"Module {p.Module.ModuleOrder} · {p.Module.Name}",
                ReleaseType = p.Module.ReleaseType,
                GrossAmountEgp = p.Amount,
                TeacherShareEgp = p.Status == "Approved" ? p.Amount * sharePct / 100m : 0m,
                Status = p.Status,
                HoldExpires = p.HoldExpires,
                CreatedAt = p.CreatedAt
            }).ToList()
        };
    }

    public async Task<TeacherNotificationsViewModel> GetNotificationsAsync(string userId)
    {
        var raw = await _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .ToListAsync();

        var items = raw.Select(n => new NotificationItemViewModel
        {
            Id = n.NotificationId,
            Title = n.Title,
            Message = n.Message,
            TimeAgo = n.CreatedAt.ToString("dd MMM yyyy, HH:mm"),
            IsRead = n.IsRead,
            TargetUrl = n.TargetUrl
        }).ToList();

        return new TeacherNotificationsViewModel { UnreadCount = items.Count(i => !i.IsRead), Notifications = items };
    }

    public async Task MarkAllNotificationsReadAsync(string userId)
    {
        await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
    }

    private static readonly HashSet<string> AllowedAvatarMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp", "image/gif"
    };

    private static readonly HashSet<string> AllowedAvatarExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    private const long MaxAvatarBytes = 5 * 1024 * 1024; // 5 MB

    public static string? ResolveTeacherAvatarUrl(int teacherId, byte[]? data)
        => data is { Length: > 0 } ? $"/Teachers/Avatar/{teacherId}?v={data.Length}" : null;

    public async Task<TeacherProfileViewModel?> GetProfileAsync(string userId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;
        var user = await _userManager.FindByIdAsync(userId);

        return new TeacherProfileViewModel
        {
            FirstName = teacher.FirstName,
            SecondName = teacher.SecondName,
            Age = teacher.Age,
            ExperienceYear = teacher.ExperienceYear,
            Degree = teacher.Degree,
            School = teacher.School,
            Email = user?.Email ?? string.Empty,
            CurrentProfilePictureUrl = ResolveTeacherAvatarUrl(teacher.TeacherId, teacher.ProfilePictureData)
        };
    }

    public async Task<ServiceResult> UpdateProfileAsync(string userId, TeacherProfileViewModel model)
    {
        var teacher = await _db.Teachers.SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        if (model.ProfilePictureFile is { Length: > 0 } file)
        {
            if (file.Length > MaxAvatarBytes)
                return new(false, "Profile picture must not exceed 5 MB.");

            var ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrEmpty(ext) || !AllowedAvatarExtensions.Contains(ext) || !AllowedAvatarMimeTypes.Contains(file.ContentType))
                return new(false, "Profile picture must be a JPG, PNG, WEBP, or GIF image.");

            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            teacher.ProfilePictureData = ms.ToArray();
            teacher.ProfilePictureContentType = file.ContentType;
        }
        else if (model.RemoveProfilePicture)
        {
            teacher.ProfilePictureData = null;
            teacher.ProfilePictureContentType = null;
        }

        teacher.FirstName = model.FirstName.Trim();
        teacher.SecondName = model.SecondName.Trim();
        teacher.Age = model.Age;
        teacher.ExperienceYear = model.ExperienceYear ?? 0;
        teacher.Degree = string.IsNullOrWhiteSpace(model.Degree) ? null : model.Degree.Trim();
        teacher.School = string.IsNullOrWhiteSpace(model.School) ? null : model.School.Trim();

        await _db.SaveChangesAsync();
        return new(true);
    }
}
