using LearningPlatform.Data;
using LearningPlatform.Models.Progress;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Student;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class StudentLearningService : IStudentLearningService
{
    private readonly ApplicationDbContext _db;

    public StudentLearningService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<LearningAccessResult<ModuleOverviewViewModel>> GetModuleOverviewAsync(string userId, int moduleId)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null)
            return new(false, false, "Student profile not found.", null);

        var module = await _db.Modules.AsNoTracking()
            .Include(m => m.Course)
            .Include(m => m.QuizModule)
            .Include(m => m.Lessons).ThenInclude(l => l.QuizLessons)
            .Include(m => m.Lessons).ThenInclude(l => l.Assignments)
            .FirstOrDefaultAsync(m => m.ModuleId == moduleId);

        if (module is null)
            return new(false, true, "Module not found.", null);

        var isEnrolled = await _db.ModuleEnrollments.AsNoTracking()
            .AnyAsync(me => me.StudentId == student.StudentId && me.ModuleId == moduleId && me.AccessStatus);

        if (!isEnrolled)
            return new(false, false, "You are not enrolled in this module.", null);

        var orderedLessons = module.Lessons.OrderBy(l => l.LessonOrder).ToList();
        var lessonIds = orderedLessons.Select(l => l.LessonId).ToList();

        var progressMap = await _db.LessonProgresses.AsNoTracking()
            .Where(lp => lp.StudentId == student.StudentId && lessonIds.Contains(lp.LessonId))
            .ToDictionaryAsync(lp => lp.LessonId);

        var items = new List<ModuleLessonItemViewModel>();
        bool previousCompleted = true; // Lesson 1 is always unlocked (BR-05)

        foreach (var l in orderedLessons)
        {
            progressMap.TryGetValue(l.LessonId, out var lp);
            var isLocked = !previousCompleted;
            var status = lp?.Status ?? "Didn't Start";
            var completed = lp is not null && (lp.VideoCompleted || lp.Status == "Completed");

            items.Add(new ModuleLessonItemViewModel
            {
                LessonId = l.LessonId,
                LessonOrder = l.LessonOrder,
                Title = l.Title,
                Summary = l.Description,
                IsLocked = isLocked,
                Status = status,
                HasQuiz = l.QuizLessons.Count > 0,
                HasAssignment = l.Assignments.Count > 0
            });

            previousCompleted = completed;
        }

        var completedCount = orderedLessons.Count(l => progressMap.TryGetValue(l.LessonId, out var lp) && (lp.VideoCompleted || lp.Status == "Completed"));
        var pct = orderedLessons.Count > 0 ? Math.Round((double)completedCount * 100.0 / orderedLessons.Count, 0) : 0;
        var allCompleted = orderedLessons.Count > 0 && completedCount == orderedLessons.Count;

        var enrolledModuleIds = (await _db.ModuleEnrollments.AsNoTracking()
            .Where(me => me.StudentId == student.StudentId && me.AccessStatus)
            .Select(me => me.ModuleId)
            .ToListAsync()).ToHashSet();

        var courseModules = await _db.Modules.AsNoTracking()
            .Where(m => m.CourseId == module.CourseId)
            .OrderBy(m => m.ModuleOrder)
            .Select(m => new StudentCourseModuleItemViewModel
            {
                ModuleId = m.ModuleId,
                ModuleOrder = m.ModuleOrder,
                Name = m.Name,
                LessonCount = m.Lessons.Count,
                Price = m.Price,
                IsEnrolled = enrolledModuleIds.Contains(m.ModuleId)
            })
            .ToListAsync();

        var model = new ModuleOverviewViewModel
        {
            CourseId = module.CourseId,
            CourseName = module.Course.Name,
            ModuleId = module.ModuleId,
            ModuleName = module.Name,
            Description = module.Description,
            ModuleOrder = module.ModuleOrder,
            ModuleProgressPercent = pct,
            Lessons = items,
            MandatoryQuizId = module.QuizModule?.QuizModuleId ?? 0,
            MandatoryQuizTitle = module.QuizModule?.Title ?? "Module Quiz",
            IsMandatoryQuizUnlocked = module.QuizModule is not null && allCompleted,
            CourseModules = courseModules
        };

        return new(true, false, null, model);
    }

    public async Task<LearningAccessResult<LessonPlayerViewModel>> GetLessonPlayerAsync(string userId, int lessonId)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null)
            return new(false, false, "Student profile not found.", null);

        var lesson = await _db.Lessons.AsNoTrackingWithIdentityResolution()
            .Include(l => l.Module).ThenInclude(m => m.Course)
            .Include(l => l.Module).ThenInclude(m => m.Lessons)
            .Include(l => l.QuizLessons)
            .Include(l => l.Assignments)
            .FirstOrDefaultAsync(l => l.LessonId == lessonId);

        if (lesson is null)
            return new(false, true, "Lesson not found.", null);

        var isEnrolled = await _db.ModuleEnrollments.AsNoTracking()
            .AnyAsync(me => me.StudentId == student.StudentId && me.ModuleId == lesson.ModuleId && me.AccessStatus);

        if (!isEnrolled)
            return new(false, false, "You are not enrolled in this module.", null);

        var orderedLessons = lesson.Module.Lessons.OrderBy(l => l.LessonOrder).ToList();
        var idx = orderedLessons.FindIndex(l => l.LessonId == lessonId);

        // Sequential lesson locking (BR-05)
        if (idx > 0)
        {
            var prevLessonId = orderedLessons[idx - 1].LessonId;
            var prevDone = await _db.LessonProgresses.AsNoTracking()
                .AnyAsync(lp => lp.StudentId == student.StudentId && lp.LessonId == prevLessonId && (lp.VideoCompleted || lp.Status == "Completed"));
            if (!prevDone)
                return new(false, false, "Complete the previous lesson first to unlock this lesson.", null);
        }

        var progress = await _db.LessonProgresses.AsNoTracking()
            .FirstOrDefaultAsync(lp => lp.StudentId == student.StudentId && lp.LessonId == lessonId);

        var videos = new List<LessonVideoItemViewModel>();
        if (!string.IsNullOrWhiteSpace(lesson.VideoUrl))
        {
            videos.Add(new LessonVideoItemViewModel
            {
                Title = lesson.Title,
                OriginalUrl = lesson.VideoUrl,
                YouTubeVideoId = LessonPlayerViewModel.ExtractYouTubeVideoId(lesson.VideoUrl),
                HasStartedPlaying = progress?.VideoCompleted ?? false
            });
        }

        var model = new LessonPlayerViewModel
        {
            CourseId = lesson.Module.CourseId,
            CourseName = lesson.Module.Course.Name,
            ModuleId = lesson.ModuleId,
            ModuleName = $"Module {lesson.Module.ModuleOrder} · {lesson.Module.Name}",
            LessonId = lesson.LessonId,
            Title = lesson.Title,
            Description = lesson.Description,
            LessonOrder = lesson.LessonOrder,
            VideoUrls = videos.Select(v => v.OriginalUrl).ToList(),
            Videos = videos,
            HasStartedVideo = progress?.VideoCompleted ?? false,
            Status = progress?.Status ?? "Didn't Start",
            PreviousLessonId = idx > 0 ? orderedLessons[idx - 1].LessonId : null,
            NextLessonId = idx >= 0 && idx < orderedLessons.Count - 1 ? orderedLessons[idx + 1].LessonId : null,
            LessonQuizId = lesson.QuizLessons.OrderBy(q => q.QuizOrder).Select(q => (int?)q.QuizLessonId).FirstOrDefault(),
            AssignmentId = lesson.Assignments.OrderBy(a => a.CreatedAt).Select(a => (int?)a.AssignmentId).FirstOrDefault()
        };

        return new(true, false, null, model);
    }

    public async Task<ServiceResult> MarkVideoStartedAsync(string userId, int lessonId)
    {
        var student = await _db.Students.SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null)
            return new(false, "Student profile not found.");

        var lesson = await _db.Lessons
            .Include(l => l.Module).ThenInclude(m => m.Lessons)
            .FirstOrDefaultAsync(l => l.LessonId == lessonId);

        if (lesson is null)
            return new(false, "Lesson not found.");

        var isEnrolled = await _db.ModuleEnrollments
            .AnyAsync(me => me.StudentId == student.StudentId && me.ModuleId == lesson.ModuleId && me.AccessStatus);

        if (!isEnrolled)
            return new(false, "Not enrolled in this module.");

        var orderedLessons = lesson.Module.Lessons.OrderBy(l => l.LessonOrder).ToList();
        var idx = orderedLessons.FindIndex(l => l.LessonId == lessonId);
        if (idx > 0)
        {
            var prevLessonId = orderedLessons[idx - 1].LessonId;
            var prevDone = await _db.LessonProgresses
                .AnyAsync(lp => lp.StudentId == student.StudentId && lp.LessonId == prevLessonId && (lp.VideoCompleted || lp.Status == "Completed"));
            if (!prevDone)
                return new(false, "Previous lesson is not completed yet.");
        }

        var lp = await _db.LessonProgresses
            .FirstOrDefaultAsync(x => x.StudentId == student.StudentId && x.LessonId == lessonId);

        if (lp is null)
        {
            _db.LessonProgresses.Add(new LessonProgress
            {
                StudentId = student.StudentId,
                LessonId = lessonId,
                VideoCompleted = true,
                Status = "Completed",
                LastAccessed = DateTime.UtcNow
            });
        }
        else
        {
            lp.VideoCompleted = true;
            lp.Status = "Completed";
            lp.LastAccessed = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return new(true);
    }
}
