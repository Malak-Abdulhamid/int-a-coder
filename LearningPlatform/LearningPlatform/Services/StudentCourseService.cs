using LearningPlatform.Data;
using LearningPlatform.Models.Progress;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Student;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class StudentCourseService : IStudentCourseService
{
    private readonly ApplicationDbContext _db;

    public StudentCourseService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<StudentDashboardViewModel> GetDashboardAsync(string userId)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null)
            return new StudentDashboardViewModel { StudentName = "Student" };

        var enrolledCards = await BuildEnrolledCourseCardsAsync(student.StudentId);
        var completedLessons = enrolledCards.Sum(c => c.CompletedLessons);
        var totalLessons = enrolledCards.Sum(c => c.TotalLessons);
        var overallProgress = totalLessons > 0 ? Math.Round((double)completedLessons * 100.0 / totalLessons, 0) : 0;

        var enrolledModuleIds = await _db.ModuleEnrollments.AsNoTracking()
            .Where(me => me.StudentId == student.StudentId && me.AccessStatus)
            .Select(me => me.ModuleId)
            .ToListAsync();

        var submittedAssignmentIds = await _db.AssignmentSubmissions.AsNoTracking()
            .Where(s => s.StudentId == student.StudentId)
            .Select(s => s.AssignmentId)
            .Distinct()
            .ToListAsync();

        var pendingAssignments = await _db.Assignments.AsNoTracking()
            .Include(a => a.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
            .Where(a => enrolledModuleIds.Contains(a.Lesson.ModuleId) && !submittedAssignmentIds.Contains(a.AssignmentId))
            .OrderBy(a => a.CreatedAt)
            .Take(5)
            .ToListAsync();

        var upcoming = new List<UpcomingAssessmentViewModel>();
        foreach (var a in pendingAssignments.Take(3))
        {
            upcoming.Add(new UpcomingAssessmentViewModel
            {
                Id = a.AssignmentId,
                Title = a.Title,
                CourseName = a.Lesson.Module.Course.Name,
                Kind = "Assignment",
                ActionUrl = $"/Student/Assessments/Assignment/{a.AssignmentId}",
                DueLabel = $"Max {a.MaxGrade:0.##} marks · Non-blocking"
            });
        }

        // Also include upcoming mandatory module quizzes not yet attempted
        var attemptedModuleQuizIds = await _db.QuizAttempts.AsNoTracking()
            .Where(qa => qa.StudentId == student.StudentId && qa.QuizModuleId != null)
            .Select(qa => qa.QuizModuleId!.Value)
            .Distinct()
            .ToListAsync();

        var pendingModuleQuizzes = await _db.QuizModules.AsNoTracking()
            .Include(q => q.Module).ThenInclude(m => m.Course)
            .Where(q => enrolledModuleIds.Contains(q.ModuleId) && !attemptedModuleQuizIds.Contains(q.QuizModuleId))
            .Take(2)
            .ToListAsync();

        foreach (var q in pendingModuleQuizzes)
        {
            upcoming.Insert(0, new UpcomingAssessmentViewModel
            {
                Id = q.QuizModuleId,
                Title = q.Title,
                CourseName = q.Module.Course.Name,
                Kind = "Module Quiz",
                ActionUrl = $"/Student/Assessments/TakeQuiz?quizId={q.QuizModuleId}&type=Module",
                DueLabel = $"Mandatory · {q.TotalMarks:0.##} marks"
            });
        }

        return new StudentDashboardViewModel
        {
            StudentName = student.FirstName,
            EnrolledCoursesCount = enrolledCards.Count,
            CompletedLessonsCount = completedLessons,
            OverallProgressPercent = overallProgress,
            PendingAssignmentsCount = pendingAssignments.Count,
            ContinueLearning = enrolledCards,
            UpcomingAssessments = upcoming.Take(4).ToList()
        };
    }

    public async Task<MyCoursesViewModel> GetMyCoursesAsync(string userId, string? statusFilter)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        var filter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;
        if (student is null)
            return new MyCoursesViewModel { FilterStatus = filter };

        var cards = await BuildEnrolledCourseCardsAsync(student.StudentId);
        var filtered = filter switch
        {
            "In Progress" => cards.Where(c => c.Status == "In Progress").ToList(),
            "Completed" => cards.Where(c => c.Status == "Completed").ToList(),
            _ => cards
        };

        return new MyCoursesViewModel { FilterStatus = filter, Courses = filtered };
    }

    public async Task<EnrollResult> EnrollFreeAsync(string userId, int moduleId)
    {
        var student = await _db.Students.SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null)
            return new EnrollResult("Error", "Student profile not found.", moduleId, 0);

        var module = await _db.Modules
            .Include(m => m.Course)
            .FirstOrDefaultAsync(m => m.ModuleId == moduleId && m.Course.Status == "Approved");

        if (module is null)
            return new EnrollResult("Error", "Module not found or course is not approved.", moduleId, 0);

        var learningUrl = $"/Student/Learning/Module/{module.ModuleId}";

        var existingModuleEnrollment = await _db.ModuleEnrollments
            .FirstOrDefaultAsync(me => me.StudentId == student.StudentId && me.ModuleId == module.ModuleId);

        if (existingModuleEnrollment is { AccessStatus: true })
        {
            return new EnrollResult("AlreadyEnrolled", "You are already enrolled in this module!", module.ModuleId, module.CourseId, learningUrl);
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var hasCourseEnrollment = await _db.Enrollments
                .AnyAsync(e => e.StudentId == student.StudentId && e.CourseId == module.CourseId);

            if (!hasCourseEnrollment)
            {
                _db.Enrollments.Add(new Enrollment
                {
                    StudentId = student.StudentId,
                    CourseId = module.CourseId,
                    AccessStatus = true,
                    EnrollmentType = "Free",
                    Date = DateTime.UtcNow
                });
            }

            if (existingModuleEnrollment is null)
            {
                _db.ModuleEnrollments.Add(new ModuleEnrollment
                {
                    StudentId = student.StudentId,
                    ModuleId = module.ModuleId,
                    AccessStatus = true,
                    EnrolledAt = DateTime.UtcNow
                });
            }
            else
            {
                existingModuleEnrollment.AccessStatus = true;
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return new EnrollResult("Success", "Successfully enrolled in the module!", module.ModuleId, module.CourseId, learningUrl);
        }
        catch
        {
            await tx.RollbackAsync();
            return new EnrollResult("Error", "Could not complete enrollment right now. Please try again.", module.ModuleId, module.CourseId);
        }
    }

    internal async Task<List<EnrolledCourseCardViewModel>> BuildEnrolledCourseCardsAsync(int studentId)
    {
        var enrollments = await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == studentId && e.AccessStatus)
            .Include(e => e.Course).ThenInclude(c => c.Teacher)
            .Include(e => e.Course).ThenInclude(c => c.Modules).ThenInclude(m => m.Lessons)
            .Include(e => e.Course).ThenInclude(c => c.Modules).ThenInclude(m => m.QuizModule)
            .ToListAsync();

        var completedLessonIds = (await _db.LessonProgresses.AsNoTracking()
            .Where(lp => lp.StudentId == studentId && (lp.VideoCompleted || lp.Status == "Completed"))
            .Select(lp => lp.LessonId)
            .ToListAsync()).ToHashSet();

        var attemptedModuleQuizIds = (await _db.QuizAttempts.AsNoTracking()
            .Where(qa => qa.StudentId == studentId && qa.QuizModuleId != null && qa.SubmittedAt != null)
            .Select(qa => qa.QuizModuleId!.Value)
            .ToListAsync()).ToHashSet();

        var enrolledModuleIds = (await _db.ModuleEnrollments.AsNoTracking()
            .Where(me => me.StudentId == studentId && me.AccessStatus)
            .Select(me => me.ModuleId)
            .ToListAsync()).ToHashSet();

        var result = new List<EnrolledCourseCardViewModel>();
        foreach (var enr in enrollments)
        {
            var c = enr.Course;
            var orderedModules = c.Modules.OrderBy(m => m.ModuleOrder).ToList();
            var enrolledModules = orderedModules.Where(m => enrolledModuleIds.Contains(m.ModuleId)).ToList();
            var enrolledLessons = enrolledModules.SelectMany(m => m.Lessons.OrderBy(l => l.LessonOrder)).ToList();
            var totalLessons = enrolledLessons.Count;
            var completedCount = enrolledLessons.Count(l => completedLessonIds.Contains(l.LessonId));
            var pct = totalLessons > 0 ? Math.Round((double)completedCount * 100.0 / totalLessons, 0) : 0;

            var firstEnrolledModule = enrolledModules.FirstOrDefault()
                ?? orderedModules.FirstOrDefault();

            var nextLesson = firstEnrolledModule?.Lessons
                .OrderBy(l => l.LessonOrder)
                .FirstOrDefault(l => !completedLessonIds.Contains(l.LessonId))
                ?? firstEnrolledModule?.Lessons.OrderBy(l => l.LessonOrder).FirstOrDefault();

            // BR-11: eligible to review if >= 1 module completed (all lessons video completed + mandatory quiz attempted)
            var canReview = enrolledModules.Any(m =>
                m.Lessons.Count > 0 &&
                m.Lessons.All(l => completedLessonIds.Contains(l.LessonId)) &&
                (m.QuizModule is null || attemptedModuleQuizIds.Contains(m.QuizModule.QuizModuleId)));

            var lower = c.Name.ToLowerInvariant();
            var langTag = lower.Contains("python") ? "Py" : lower.Contains("c++") ? "C++" : lower.Contains("js") || lower.Contains("javascript") ? "JS" : "</>";
            var tone = lower.Contains("html") || lower.Contains("css") || lower.Contains("web") ? "peach" : "mint";

            result.Add(new EnrolledCourseCardViewModel
            {
                CourseId = c.CourseId,
                CourseName = c.Name,
                TeacherName = $"{c.Teacher.FirstName} {c.Teacher.SecondName}",
                Grade = c.Grade,
                LanguageTag = langTag,
                BannerTone = tone,
                CompletedLessons = completedCount,
                TotalLessons = totalLessons,
                ProgressPercent = pct,
                Status = totalLessons > 0 && completedCount >= totalLessons ? "Completed" : "In Progress",
                ContinueModuleId = firstEnrolledModule?.ModuleId ?? 0,
                ContinueLessonId = nextLesson?.LessonId,
                CanReview = canReview,
                Modules = orderedModules.Select(m => new StudentCourseModuleItemViewModel
                {
                    ModuleId = m.ModuleId,
                    ModuleOrder = m.ModuleOrder,
                    Name = m.Name,
                    LessonCount = m.Lessons.Count,
                    Price = m.Price,
                    IsEnrolled = enrolledModuleIds.Contains(m.ModuleId)
                }).ToList()
            });
        }

        return result;
    }
}
