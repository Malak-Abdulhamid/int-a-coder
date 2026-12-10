using LearningPlatform.Data;
using LearningPlatform.Models.Courses;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Teacher;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class TeacherCourseService : ITeacherCourseService
{
    private readonly ApplicationDbContext _db;

    public TeacherCourseService(ApplicationDbContext db) => _db = db;

    public async Task<TeacherDashboardViewModel> GetDashboardAsync(string userId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new TeacherDashboardViewModel { TeacherName = "Teacher" };

        var courses = await _db.Courses.AsNoTracking()
            .Where(c => c.TeacherId == teacher.TeacherId)
            .Include(c => c.Modules)
            .Include(c => c.Enrollments)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var courseIds = courses.Select(c => c.CourseId).ToList();

        var enrolledStudents = await _db.Enrollments.AsNoTracking()
            .Where(e => courseIds.Contains(e.CourseId) && e.AccessStatus)
            .Select(e => e.StudentId)
            .Distinct()
            .CountAsync();

        var weekAgo = DateTime.UtcNow.AddDays(-7);
        var activeThisWeek = await _db.LessonProgresses.AsNoTracking()
            .Where(lp => lp.LastAccessed >= weekAgo && courseIds.Contains(lp.Lesson.Module.CourseId))
            .Select(lp => lp.StudentId)
            .Distinct()
            .CountAsync();

        var gradedAttempts = await _db.QuizAttempts.AsNoTracking()
            .Where(a => a.Grade != null &&
                ((a.QuizModule != null && courseIds.Contains(a.QuizModule.Module.CourseId)) ||
                 (a.QuizLesson != null && courseIds.Contains(a.QuizLesson.Lesson.Module.CourseId))))
            .Select(a => new
            {
                Grade = a.Grade!.Value,
                Total = a.QuizModule != null ? a.QuizModule.TotalMarks : a.QuizLesson!.TotalMarks
            })
            .ToListAsync();

        var avgQuizPct = gradedAttempts.Count > 0
            ? Math.Round(gradedAttempts.Where(x => x.Total > 0).DefaultIfEmpty().Average(x => x is null ? 0 : (double)(x.Grade * 100m / x.Total)), 0)
            : 0;

        var pendingAssignments = await _db.AssignmentSubmissions.AsNoTracking()
            .CountAsync(s => s.Status == "Submitted" && courseIds.Contains(s.Assignment.Lesson.Module.CourseId));

        var pendingQuizzes = await _db.QuizAttemptAnswers.AsNoTracking()
            .Where(a => a.WrittenQuestionId != null && a.MarksAwarded == null &&
                ((a.Attempt.QuizModule != null && courseIds.Contains(a.Attempt.QuizModule.Module.CourseId)) ||
                 (a.Attempt.QuizLesson != null && courseIds.Contains(a.Attempt.QuizLesson.Lesson.Module.CourseId))))
            .Select(a => a.AttemptId)
            .Distinct()
            .CountAsync();

        // Earnings snapshot
        var sharePct = await _db.PlatformSettings.AsNoTracking().Select(s => (int?)s.TeacherSharePercent).FirstOrDefaultAsync() ?? 90;
        var approvedTxs = await _db.PaymentTransactions.AsNoTracking()
            .Where(p => p.TeacherId == teacher.TeacherId && p.Status == "Approved")
            .ToListAsync();

        var now = DateTime.UtcNow;
        var available = approvedTxs.Where(p => p.HoldExpires == null || p.HoldExpires <= now).Sum(p => p.Amount * sharePct / 100m);
        var onHold = approvedTxs.Where(p => p.HoldExpires != null && p.HoldExpires > now).Sum(p => p.Amount * sharePct / 100m);

        // Last 7 days activity bars
        var recentAccess = await _db.LessonProgresses.AsNoTracking()
            .Where(lp => lp.LastAccessed >= weekAgo && courseIds.Contains(lp.Lesson.Module.CourseId))
            .Select(lp => lp.LastAccessed.Date)
            .ToListAsync();

        var dailyPoints = new List<DailyActivePointViewModel>();
        var rawCounts = Enumerable.Range(0, 7)
            .Select(offset => DateTime.UtcNow.Date.AddDays(-6 + offset))
            .Select(day => (Day: day.ToString("ddd"), Count: recentAccess.Count(d => d == day)))
            .ToList();
        var maxCount = Math.Max(1, rawCounts.Max(x => x.Count));
        foreach (var pt in rawCounts)
        {
            dailyPoints.Add(new DailyActivePointViewModel
            {
                Day = pt.Day,
                Count = pt.Count,
                HeightPercent = Math.Max(12, (int)Math.Round(pt.Count * 100.0 / maxCount))
            });
        }

        return new TeacherDashboardViewModel
        {
            TeacherName = $"{teacher.FirstName} {teacher.SecondName}",
            EnrolledStudentsCount = enrolledStudents,
            ActiveThisWeekCount = activeThisWeek,
            AverageQuizScorePercent = avgQuizPct,
            NeedsGradingCount = pendingAssignments + pendingQuizzes,
            AvailableBalanceEgp = available,
            OnHoldBalanceEgp = onHold,
            WeeklyActivity = dailyPoints,
            Courses = courses.Select(MapSummary).ToList()
        };
    }

    public async Task<TeacherCoursesViewModel> GetCoursesAsync(string userId, string? statusFilter)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        var filter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;
        if (teacher is null) return new TeacherCoursesViewModel { StatusFilter = filter };

        IQueryable<Course> q = _db.Courses.AsNoTracking()
            .Where(c => c.TeacherId == teacher.TeacherId)
            .Include(c => c.Modules)
            .Include(c => c.Enrollments);

        if (!string.Equals(filter, "All", StringComparison.OrdinalIgnoreCase))
            q = q.Where(c => c.Status == filter);

        var list = await q.OrderByDescending(c => c.CreatedAt).ToListAsync();
        return new TeacherCoursesViewModel
        {
            StatusFilter = filter,
            Courses = list.Select(MapSummary).ToList()
        };
    }

    public async Task<CourseManageViewModel?> GetCourseManageAsync(string userId, int courseId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;

        var c = await _db.Courses.AsNoTracking()
            .Where(x => x.CourseId == courseId && x.TeacherId == teacher.TeacherId)
            .Include(x => x.Modules).ThenInclude(m => m.Lessons)
            .Include(x => x.Enrollments)
            .Include(x => x.CourseReviews.Where(r => r.Status == "Not Hidden"))
            .FirstOrDefaultAsync();

        if (c is null) return null;

        var pendingGrading = await _db.AssignmentSubmissions.AsNoTracking()
            .CountAsync(s => s.Status == "Submitted" && s.Assignment.Lesson.Module.CourseId == c.CourseId);

        return new CourseManageViewModel
        {
            CourseId = c.CourseId,
            Name = c.Name,
            Description = c.Description ?? string.Empty,
            Grade = c.Grade,
            Term = c.Term,
            Status = c.Status,
            ModuleCount = c.Modules.Count,
            LessonCount = c.Modules.Sum(m => m.Lessons.Count),
            EnrolledStudents = c.Enrollments.Count,
            AverageRating = c.CourseReviews.Count > 0 ? Math.Round(c.CourseReviews.Average(r => r.RatingValue), 1) : 0,
            PendingGradingCount = pendingGrading
        };
    }

    private static readonly HashSet<string> AllowedImageMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp", "image/gif"
    };

    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    private const long MaxCoverImageBytes = 5 * 1024 * 1024; // 5 MB

    public static string? ResolveCoverImageUrl(int courseId, byte[]? coverImageData, string? urlImage)
    {
        if (coverImageData is { Length: > 0 })
            return $"/Courses/CoverImage/{courseId}?v={coverImageData.Length}";
        if (!string.IsNullOrWhiteSpace(urlImage))
            return urlImage.Trim();
        return null;
    }

    private static async Task<(bool Ok, string? Error, byte[]? Data, string? ContentType)> ReadAndValidateCoverImageAsync(Microsoft.AspNetCore.Http.IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return (true, null, null, null);

        if (file.Length > MaxCoverImageBytes)
            return (false, "Cover image must be 5 MB or smaller.", null, null);

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedImageExtensions.Contains(ext) || !AllowedImageMimeTypes.Contains(file.ContentType))
            return (false, "Cover image must be a JPG, PNG, WebP, or GIF file.", null, null);

        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        return (true, null, ms.ToArray(), file.ContentType);
    }

    public async Task<ServiceResult> CreateCourseAsync(string userId, CourseBasicsFormViewModel model)
    {
        var teacher = await _db.Teachers.SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        var imgResult = await ReadAndValidateCoverImageAsync(model.CoverImageFile);
        if (!imgResult.Ok) return new(false, imgResult.Error);

        var course = new Course
        {
            Name = model.Name.Trim(),
            Description = model.Description?.Trim(),
            Grade = model.Grade.Trim(),
            Term = model.Term.Trim(),
            UrlImage = string.IsNullOrWhiteSpace(model.ImageUrl) ? null : model.ImageUrl.Trim(),
            CoverImageData = imgResult.Data,
            CoverImageContentType = imgResult.ContentType,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow,
            TeacherId = teacher.TeacherId
        };
        _db.Courses.Add(course);
        await _db.SaveChangesAsync();
        return new(true, CreatedId: course.CourseId);
    }

    public async Task<CourseBasicsFormViewModel?> GetEditCourseAsync(string userId, int courseId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;

        var c = await _db.Courses.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CourseId == courseId && x.TeacherId == teacher.TeacherId);
        if (c is null) return null;

        var hasUploaded = c.CoverImageData is { Length: > 0 };
        return new CourseBasicsFormViewModel
        {
            CourseId = c.CourseId,
            Name = c.Name,
            Description = c.Description,
            Grade = c.Grade,
            Term = c.Term,
            ImageUrl = c.UrlImage,
            HasUploadedCoverImage = hasUploaded,
            ResolvedCoverImageUrl = ResolveCoverImageUrl(c.CourseId, c.CoverImageData, c.UrlImage)
        };
    }

    public async Task<ServiceResult> UpdateCourseAsync(string userId, CourseBasicsFormViewModel model)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null || !model.CourseId.HasValue) return new(false, "Course not found.");

        var c = await _db.Courses.FirstOrDefaultAsync(x => x.CourseId == model.CourseId.Value && x.TeacherId == teacher.TeacherId);
        if (c is null) return new(false, "Course not found or access denied.");

        var imgResult = await ReadAndValidateCoverImageAsync(model.CoverImageFile);
        if (!imgResult.Ok) return new(false, imgResult.Error);

        c.Name = model.Name.Trim();
        c.Description = model.Description?.Trim();
        c.Grade = model.Grade.Trim();
        c.Term = model.Term.Trim();
        c.UrlImage = string.IsNullOrWhiteSpace(model.ImageUrl) ? null : model.ImageUrl.Trim();

        if (imgResult.Data is { Length: > 0 })
        {
            c.CoverImageData = imgResult.Data;
            c.CoverImageContentType = imgResult.ContentType;
        }
        else if (model.RemoveUploadedCoverImage)
        {
            c.CoverImageData = null;
            c.CoverImageContentType = null;
        }

        await _db.SaveChangesAsync();
        return new(true, CreatedId: c.CourseId);
    }

    public async Task<CourseCurriculumViewModel?> GetCurriculumAsync(string userId, int courseId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;

        var c = await _db.Courses.AsNoTracking()
            .Where(x => x.CourseId == courseId && x.TeacherId == teacher.TeacherId)
            .Include(x => x.Modules).ThenInclude(m => m.QuizModule)
            .Include(x => x.Modules).ThenInclude(m => m.Lessons).ThenInclude(l => l.QuizLessons)
            .Include(x => x.Modules).ThenInclude(m => m.Lessons).ThenInclude(l => l.Assignments)
            .FirstOrDefaultAsync();

        if (c is null) return null;

        return new CourseCurriculumViewModel
        {
            CourseId = c.CourseId,
            CourseName = c.Name,
            Status = c.Status,
            NewModule = new AddModuleInputViewModel
            {
                CourseId = c.CourseId,
                ModuleOrder = c.Modules.Count > 0 ? c.Modules.Max(m => m.ModuleOrder) + 1 : 1,
                ReleaseType = "Progressive",
                Price = 0
            },
            Modules = c.Modules.OrderBy(m => m.ModuleOrder).Select(m => new CurriculumModuleItemViewModel
            {
                ModuleId = m.ModuleId,
                ModuleOrder = m.ModuleOrder,
                Name = m.Name,
                ReleaseType = m.ReleaseType,
                Price = m.Price,
                HasMandatoryQuiz = m.QuizModule is not null,
                MandatoryQuizId = m.QuizModule?.QuizModuleId,
                Lessons = m.Lessons.OrderBy(l => l.LessonOrder).Select(l => new CurriculumLessonItemViewModel
                {
                    LessonId = l.LessonId,
                    LessonOrder = l.LessonOrder,
                    Title = l.Title,
                    HasVideo = !string.IsNullOrWhiteSpace(l.VideoUrl),
                    HasQuiz = l.QuizLessons.Count > 0,
                    QuizId = l.QuizLessons.OrderBy(q => q.QuizOrder).Select(q => (int?)q.QuizLessonId).FirstOrDefault(),
                    HasAssignment = l.Assignments.Count > 0,
                    AssignmentId = l.Assignments.OrderBy(a => a.CreatedAt).Select(a => (int?)a.AssignmentId).FirstOrDefault()
                }).ToList()
            }).ToList()
        };
    }

    public async Task<ServiceResult> AddModuleAsync(string userId, AddModuleInputViewModel model)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        var ownsCourse = await _db.Courses.AsNoTracking()
            .AnyAsync(c => c.CourseId == model.CourseId && c.TeacherId == teacher.TeacherId);
        if (!ownsCourse) return new(false, "Course not found or access denied.");

        var releaseType = string.Equals(model.ReleaseType, "FullyRecorded", StringComparison.OrdinalIgnoreCase)
            ? "FullyRecorded"
            : "Progressive";

        var module = new Module
        {
            CourseId = model.CourseId,
            Name = model.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            ModuleOrder = model.ModuleOrder,
            ReleaseType = releaseType,
            Price = Math.Max(0, model.Price)
        };

        _db.Modules.Add(module);
        await _db.SaveChangesAsync();
        return new(true, CreatedId: module.ModuleId);
    }

    public async Task<ServiceResult> DeleteModuleAsync(string userId, int moduleId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        var module = await _db.Modules
            .Include(m => m.Course)
            .Include(m => m.QuizModule)
            .Include(m => m.Lessons).ThenInclude(l => l.QuizLessons)
            .Include(m => m.Lessons).ThenInclude(l => l.Assignments)
            .FirstOrDefaultAsync(m => m.ModuleId == moduleId && m.Course.TeacherId == teacher.TeacherId);
        if (module is null) return new(false, "Module not found or access denied.");

        var hasEnrollments = await _db.ModuleEnrollments.AnyAsync(me => me.ModuleId == module.ModuleId);
        var hasPayments = await _db.PaymentTransactions.AnyAsync(p => p.ModuleId == module.ModuleId);
        if (hasEnrollments || hasPayments)
            return new(false, "Cannot delete this module because students are enrolled or have payment records for it.");

        var lessonIds = module.Lessons.Select(l => l.LessonId).ToList();
        var lessonQuizIds = module.Lessons.SelectMany(l => l.QuizLessons).Select(q => q.QuizLessonId).ToList();
        var assignmentIds = module.Lessons.SelectMany(l => l.Assignments).Select(a => a.AssignmentId).ToList();

        var hasAttempts = (module.QuizModule is not null && await _db.QuizAttempts.AnyAsync(a => a.QuizModuleId == module.QuizModule.QuizModuleId)) ||
                          (lessonQuizIds.Count > 0 && await _db.QuizAttempts.AnyAsync(a => a.QuizLessonId != null && lessonQuizIds.Contains(a.QuizLessonId.Value)));
        var hasSubmissions = assignmentIds.Count > 0 && await _db.AssignmentSubmissions.AnyAsync(s => assignmentIds.Contains(s.AssignmentId));
        if (hasAttempts || hasSubmissions)
            return new(false, "Cannot delete this module because student quiz attempts or assignment submissions exist.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            if (lessonIds.Count > 0)
            {
                var progresses = await _db.LessonProgresses.Where(lp => lessonIds.Contains(lp.LessonId)).ToListAsync();
                _db.LessonProgresses.RemoveRange(progresses);
            }

            if (lessonQuizIds.Count > 0)
            {
                var lMcqs = await _db.Mcqs.Where(m => m.QuizLessonId != null && lessonQuizIds.Contains(m.QuizLessonId.Value)).ToListAsync();
                var lWrittens = await _db.QuestionWrittens.Where(w => w.QuizLessonId != null && lessonQuizIds.Contains(w.QuizLessonId.Value)).ToListAsync();
                _db.Mcqs.RemoveRange(lMcqs);
                _db.QuestionWrittens.RemoveRange(lWrittens);
                _db.QuizLessons.RemoveRange(module.Lessons.SelectMany(l => l.QuizLessons));
            }

            if (assignmentIds.Count > 0)
                _db.Assignments.RemoveRange(module.Lessons.SelectMany(l => l.Assignments));

            if (module.Lessons.Count > 0)
                _db.Lessons.RemoveRange(module.Lessons);

            if (module.QuizModule is not null)
            {
                var mMcqs = await _db.Mcqs.Where(m => m.QuizModuleId == module.QuizModule.QuizModuleId).ToListAsync();
                var mWrittens = await _db.QuestionWrittens.Where(w => w.QuizModuleId == module.QuizModule.QuizModuleId).ToListAsync();
                _db.Mcqs.RemoveRange(mMcqs);
                _db.QuestionWrittens.RemoveRange(mWrittens);
                _db.QuizModules.Remove(module.QuizModule);
            }

            var courseId = module.CourseId;
            _db.Modules.Remove(module);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, CreatedId: courseId);
        }
        catch
        {
            await tx.RollbackAsync();
            return new(false, "Could not delete module right now.");
        }
    }

    public async Task<CoursePricingApprovalViewModel?> GetPricingApprovalAsync(string userId, int courseId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;

        var c = await _db.Courses.AsNoTracking()
            .Where(x => x.CourseId == courseId && x.TeacherId == teacher.TeacherId)
            .Include(x => x.Modules).ThenInclude(m => m.Lessons)
            .Include(x => x.Modules).ThenInclude(m => m.QuizModule)
            .FirstOrDefaultAsync();

        if (c is null) return null;

        return new CoursePricingApprovalViewModel
        {
            CourseId = c.CourseId,
            CourseName = c.Name,
            Status = c.Status,
            HasFirstLessonPrepared = c.Modules.Any(m => m.Lessons.Any()),
            AllModulesHaveMandatoryQuiz = c.Modules.Any() && c.Modules.All(m => m.QuizModule is not null),
            Modules = c.Modules.OrderBy(m => m.ModuleOrder).Select(m => new ModulePricingItemViewModel
            {
                ModuleId = m.ModuleId,
                Name = $"Module {m.ModuleOrder} · {m.Name}",
                ReleaseType = m.ReleaseType,
                Price = m.Price
            }).ToList()
        };
    }

    public async Task<ServiceResult> SubmitPricingApprovalAsync(string userId, CoursePricingApprovalViewModel model)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        var c = await _db.Courses
            .Where(x => x.CourseId == model.CourseId && x.TeacherId == teacher.TeacherId)
            .Include(x => x.Modules).ThenInclude(m => m.Lessons)
            .Include(x => x.Modules).ThenInclude(m => m.QuizModule)
            .FirstOrDefaultAsync();

        if (c is null) return new(false, "Course not found or access denied.");

        // Update module pricing and release types
        foreach (var modInput in model.Modules)
        {
            var mod = c.Modules.FirstOrDefault(m => m.ModuleId == modInput.ModuleId);
            if (mod is null) continue;
            mod.Price = Math.Max(0, modInput.Price);
            mod.ReleaseType = modInput.ReleaseType == "FullyRecorded" ? "FullyRecorded" : "Progressive";
        }

        var hasFirstLesson = c.Modules.Any(m => m.Lessons.Any());
        var allHaveQuiz = c.Modules.Any() && c.Modules.All(m => m.QuizModule is not null);

        if (!hasFirstLesson)
            return new(false, "At least the first lesson must be prepared before submitting for approval (UC-13).");
        if (!allHaveQuiz)
            return new(false, "Every module must have a mandatory module quiz before submitting (BR-07).");
        if (!model.AcknowledgementAccepted)
            return new(false, "You must accept the teacher compliance acknowledgement.");

        c.Status = "Pending";
        await _db.SaveChangesAsync();
        return new(true, CreatedId: c.CourseId);
    }

    private static TeacherCourseSummaryViewModel MapSummary(Course c) => new()
    {
        CourseId = c.CourseId,
        Name = c.Name,
        Grade = c.Grade,
        Term = c.Term,
        EnrolledStudents = c.Enrollments.Count,
        ModuleCount = c.Modules.Count,
        MinModulePriceEgp = c.Modules.Where(m => m.Price > 0).Select(m => m.Price).DefaultIfEmpty(0).Min(),
        Status = c.Status,
        AvgCompletionPercent = 0
    };
}
