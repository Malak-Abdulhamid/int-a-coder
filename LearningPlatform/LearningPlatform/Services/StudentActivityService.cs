using LearningPlatform.Data;
using LearningPlatform.Models.Operations;
using LearningPlatform.Models.Platform;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Shared;
using LearningPlatform.ViewModels.Student;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class StudentActivityService : IStudentActivityService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly StudentCourseService _courseHelper;

    public StudentActivityService(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
        _courseHelper = new StudentCourseService(db);
    }

    public async Task<StudentProgressViewModel> GetProgressAsync(string userId)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return new StudentProgressViewModel();

        var courseProgress = await _courseHelper.BuildEnrolledCourseCardsAsync(student.StudentId);
        var completedLessons = courseProgress.Sum(c => c.CompletedLessons);
        var totalLessons = courseProgress.Sum(c => c.TotalLessons);
        var pct = totalLessons > 0 ? Math.Round((double)completedLessons * 100.0 / totalLessons, 0) : 0;

        var recent = await _db.LessonProgresses.AsNoTracking()
            .Where(lp => lp.StudentId == student.StudentId)
            .Include(lp => lp.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
            .OrderByDescending(lp => lp.LastAccessed)
            .Take(10)
            .Select(lp => new LessonProgressRowViewModel
            {
                LessonId = lp.LessonId,
                CourseName = lp.Lesson.Module.Course.Name,
                ModuleName = $"Module {lp.Lesson.Module.ModuleOrder} · {lp.Lesson.Module.Name}",
                LessonTitle = lp.Lesson.Title,
                Status = lp.Status,
                LastActivityAt = lp.LastAccessed
            })
            .ToListAsync();

        var completedModules = await _db.ModuleEnrollments.AsNoTracking()
            .Where(me => me.StudentId == student.StudentId && me.AccessStatus)
            .Select(me => me.Module)
            .CountAsync(m => m.Lessons.Count > 0 && m.Lessons.All(l =>
                _db.LessonProgresses.Any(lp => lp.StudentId == student.StudentId && lp.LessonId == l.LessonId && lp.VideoCompleted)));

        return new StudentProgressViewModel
        {
            OverallProgressPercent = pct,
            CompletedLessons = completedLessons,
            TotalLessons = totalLessons,
            CompletedModules = completedModules,
            CourseProgress = courseProgress,
            RecentLessons = recent
        };
    }

    public async Task<StudentGradesViewModel> GetGradesAsync(string userId)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return new StudentGradesViewModel();

        var items = new List<GradeItemViewModel>();

        var attempts = await _db.QuizAttempts.AsNoTracking()
            .Where(a => a.StudentId == student.StudentId)
            .Include(a => a.QuizModule).ThenInclude(qm => qm!.Module).ThenInclude(m => m.Course)
            .Include(a => a.QuizLesson).ThenInclude(ql => ql!.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
            .Include(a => a.Answers)
            .OrderByDescending(a => a.SubmittedAt ?? a.StartedAt)
            .ToListAsync();

        foreach (var a in attempts)
        {
            var isModule = a.QuizModuleId.HasValue;
            var pendingManual = a.Answers.Any(ans => ans.WrittenQuestionId.HasValue && !ans.MarksAwarded.HasValue);
            items.Add(new GradeItemViewModel
            {
                CourseName = isModule ? a.QuizModule!.Module.Course.Name : a.QuizLesson!.Lesson.Module.Course.Name,
                AssessmentTitle = isModule ? a.QuizModule!.Title : a.QuizLesson!.Title,
                AssessmentType = isModule ? "Module Quiz" : "Lesson Quiz",
                Grade = pendingManual ? null : a.Grade,
                MaxGrade = isModule ? a.QuizModule!.TotalMarks : a.QuizLesson!.TotalMarks,
                Status = pendingManual ? "Submitted" : "Graded",
                Feedback = a.Feedback,
                SubmittedAt = a.SubmittedAt ?? a.StartedAt
            });
        }

        var submissions = await _db.AssignmentSubmissions.AsNoTracking()
            .Where(s => s.StudentId == student.StudentId)
            .Include(s => s.Assignment).ThenInclude(a => a.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
            .OrderByDescending(s => s.SubmittedAt)
            .ToListAsync();

        foreach (var s in submissions)
        {
            items.Add(new GradeItemViewModel
            {
                CourseName = s.Assignment.Lesson.Module.Course.Name,
                AssessmentTitle = s.Assignment.Title,
                AssessmentType = "Assignment",
                Grade = s.Grade,
                MaxGrade = s.Assignment.MaxGrade,
                Status = s.Status,
                Feedback = s.Feedback,
                SubmittedAt = s.SubmittedAt
            });
        }

        var ordered = items.OrderByDescending(i => i.SubmittedAt).ToList();
        var graded = ordered.Where(i => i.Status == "Graded" && i.Grade.HasValue && i.MaxGrade > 0).ToList();
        var avgPct = graded.Count > 0
            ? Math.Round(graded.Average(i => (double)(i.Grade!.Value * 100m / i.MaxGrade)), 0)
            : 0;

        return new StudentGradesViewModel
        {
            AveragePercent = avgPct,
            GradedCount = graded.Count,
            PendingCount = ordered.Count - graded.Count,
            Items = ordered
        };
    }

    public async Task<CourseReviewFormViewModel?> GetReviewFormAsync(string userId, int courseId)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return null;

        var course = await _db.Courses.AsNoTracking()
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .Include(c => c.Modules).ThenInclude(m => m.QuizModule)
            .FirstOrDefaultAsync(c => c.CourseId == courseId);

        if (course is null) return null;

        var eligible = await IsEligibleToReviewAsync(student.StudentId, course.Modules);
        var existing = await _db.CourseReviews.AsNoTracking()
            .FirstOrDefaultAsync(r => r.StudentId == student.StudentId && r.CourseId == courseId);

        return new CourseReviewFormViewModel
        {
            CourseId = course.CourseId,
            CourseName = course.Name,
            IsEligible = eligible,
            IsEditing = existing is not null,
            RatingValue = existing?.RatingValue ?? 5,
            WrittenReview = existing?.WrittenReview
        };
    }

    public async Task<ServiceResult> SaveReviewAsync(string userId, CourseReviewFormViewModel model)
    {
        var student = await _db.Students.SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return new(false, "Student profile not found.");

        var course = await _db.Courses.AsNoTracking()
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .Include(c => c.Modules).ThenInclude(m => m.QuizModule)
            .FirstOrDefaultAsync(c => c.CourseId == model.CourseId);

        if (course is null) return new(false, "Course not found.");

        if (!await IsEligibleToReviewAsync(student.StudentId, course.Modules))
            return new(false, "Complete at least 1 module (lessons + mandatory module quiz) before reviewing this course.");

        var existing = await _db.CourseReviews
            .FirstOrDefaultAsync(r => r.StudentId == student.StudentId && r.CourseId == model.CourseId);

        if (existing is not null)
        {
            existing.RatingValue = model.RatingValue;
            existing.WrittenReview = model.WrittenReview?.Trim();
            existing.IsEdited = true;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            _db.CourseReviews.Add(new CourseReview
            {
                StudentId = student.StudentId,
                CourseId = model.CourseId,
                RatingValue = model.RatingValue,
                WrittenReview = model.WrittenReview?.Trim(),
                Status = "Not Hidden",
                IsEdited = false,
                CreatedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();
        return new(true);
    }

    public async Task<StudentComplaintFormViewModel> GetComplaintFormAsync(string userId)
    {
        var model = new StudentComplaintFormViewModel();
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return model;

        var enrolledCourseIds = await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == student.StudentId && e.AccessStatus)
            .Select(e => e.CourseId)
            .ToListAsync();

        model.AvailableTeachers = await _db.Courses.AsNoTracking()
            .Where(c => enrolledCourseIds.Contains(c.CourseId))
            .Include(c => c.Teacher)
            .Select(c => new SelectOptionViewModel
            {
                Id = c.TeacherId,
                Label = $"{c.Teacher.FirstName} {c.Teacher.SecondName} ({c.Name})"
            })
            .Distinct()
            .ToListAsync();

        model.AvailableAssistants = await _db.CourseTAs.AsNoTracking()
            .Where(ct => enrolledCourseIds.Contains(ct.CourseId))
            .Include(ct => ct.Assistant)
            .Include(ct => ct.Course)
            .Select(ct => new SelectOptionViewModel
            {
                Id = ct.AssistantId,
                Label = $"{ct.Assistant.FirstName} {ct.Assistant.SecondName} ({ct.Course.Name})"
            })
            .Distinct()
            .ToListAsync();

        model.PreviousComplaints = await _db.FeedbackTickets.AsNoTracking()
            .Where(t => t.SubmitterStudentId == student.StudentId)
            .Include(t => t.TargetTeacher)
            .Include(t => t.TargetAssistant)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new StudentComplaintItemViewModel
            {
                TicketId = t.TicketId,
                Type = t.Type,
                TargetName = t.TargetTeacher != null
                    ? $"{t.TargetTeacher.FirstName} {t.TargetTeacher.SecondName}"
                    : t.TargetAssistant != null
                        ? $"{t.TargetAssistant.FirstName} {t.TargetAssistant.SecondName}"
                        : null,
                Description = t.Description,
                Status = t.Status,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync();

        return model;
    }

    public async Task<ServiceResult> CreateComplaintAsync(string userId, StudentComplaintFormViewModel model)
    {
        var student = await _db.Students.SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return new(false, "Student profile not found.");

        var targetRole = model.Type switch
        {
            "Teacher" => "Teacher",
            "TeachingAssistant" => "TeachingAssistant",
            _ => "Admin"
        };

        _db.FeedbackTickets.Add(new FeedbackTicket
        {
            SubmitterStudentId = student.StudentId,
            Type = model.Type,
            TargetRole = targetRole,
            TargetTeacherId = model.Type == "Teacher" ? model.TargetTeacherId : null,
            TargetAssistantId = model.Type == "TeachingAssistant" ? model.TargetAssistantId : null,
            Description = model.Description.Trim(),
            Status = "In Review",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return new(true);
    }

    public async Task<StudentNotificationsViewModel> GetNotificationsAsync(string userId)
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

        return new StudentNotificationsViewModel
        {
            UnreadCount = items.Count(i => !i.IsRead),
            Notifications = items
        };
    }

    public async Task MarkAllNotificationsReadAsync(string userId)
    {
        await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
    }

    public async Task<StudentProfileViewModel?> GetProfileAsync(string userId)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return null;

        var user = await _userManager.FindByIdAsync(userId);
        var links = await _db.Monitorships.AsNoTracking()
            .Where(m => m.StudentId == student.StudentId)
            .Include(m => m.Guardian).ThenInclude(g => g.User)
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new GuardianLinkItemViewModel
            {
                GuardianId = m.GuardianId,
                FullName = m.Guardian.FirstName + " " + m.Guardian.SecondName,
                Email = m.Guardian.User.Email,
                PhoneNumber = m.Guardian.PhoneNumber,
                IsVerified = m.IsVerified,
                RequestedAt = m.CreatedAt
            })
            .ToListAsync();

        return new StudentProfileViewModel
        {
            FirstName = student.FirstName,
            SecondName = student.SecondName,
            Age = student.Age,
            StudyYear = student.StudyYear,
            School = student.School,
            PhoneNumber = student.PhoneNumber,
            PhoneVerified = student.PhoneVerified,
            Email = user?.Email ?? string.Empty,
            PendingGuardianRequests = links.Where(l => !l.IsVerified).ToList(),
            LinkedGuardians = links.Where(l => l.IsVerified).ToList()
        };
    }

    public async Task<ServiceResult> ApproveGuardianLinkAsync(string userId, int guardianId)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return new(false, "Student profile not found.");

        var link = await _db.Monitorships
            .Include(m => m.Guardian)
            .FirstOrDefaultAsync(m => m.StudentId == student.StudentId && m.GuardianId == guardianId && !m.IsVerified);
        if (link is null) return new(false, "Pending guardian link request not found.");

        link.IsVerified = true;
        _db.Notifications.Add(new Notification
        {
            UserId = link.Guardian.UserId,
            Title = "Guardian Link Approved",
            Message = $"{student.FirstName} {student.SecondName} approved your guardian link request.",
            TargetUrl = "/Guardian/Dashboard",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return new(true);
    }

    public async Task<ServiceResult> RejectGuardianLinkAsync(string userId, int guardianId)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return new(false, "Student profile not found.");

        var link = await _db.Monitorships
            .Include(m => m.Guardian)
            .FirstOrDefaultAsync(m => m.StudentId == student.StudentId && m.GuardianId == guardianId && !m.IsVerified);
        if (link is null) return new(false, "Pending guardian link request not found.");

        var guardianUserId = link.Guardian.UserId;
        _db.Monitorships.Remove(link);
        _db.Notifications.Add(new Notification
        {
            UserId = guardianUserId,
            Title = "Guardian Link Declined",
            Message = $"{student.FirstName} {student.SecondName} declined your guardian link request.",
            TargetUrl = "/Guardian/Children/Link",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return new(true);
    }

    public async Task<ServiceResult> UpdateProfileAsync(string userId, StudentProfileViewModel model)
    {
        var student = await _db.Students.SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return new(false, "Student profile not found.");

        var newPhone = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
        var phoneChanged = !string.Equals(student.PhoneNumber, newPhone, StringComparison.Ordinal);

        student.FirstName = model.FirstName.Trim();
        student.SecondName = model.SecondName.Trim();
        student.Age = model.Age;
        student.StudyYear = model.StudyYear.Trim();
        student.School = string.IsNullOrWhiteSpace(model.School) ? null : model.School.Trim();
        student.PhoneNumber = newPhone;
        if (phoneChanged)
            student.PhoneVerified = false;

        if (phoneChanged)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is not null)
            {
                user.PhoneNumber = newPhone;
                user.PhoneNumberConfirmed = false;
                await _userManager.UpdateAsync(user);
            }
        }

        await _db.SaveChangesAsync();
        return new(true);
    }

    private async Task<bool> IsEligibleToReviewAsync(int studentId, ICollection<Models.Courses.Module> modules)
    {
        var completedLessonIds = (await _db.LessonProgresses.AsNoTracking()
            .Where(lp => lp.StudentId == studentId && lp.VideoCompleted)
            .Select(lp => lp.LessonId)
            .ToListAsync()).ToHashSet();

        var attemptedModuleQuizIds = (await _db.QuizAttempts.AsNoTracking()
            .Where(a => a.StudentId == studentId && a.QuizModuleId != null && a.SubmittedAt != null)
            .Select(a => a.QuizModuleId!.Value)
            .ToListAsync()).ToHashSet();

        return modules.Any(m =>
            m.Lessons.Count > 0 &&
            m.Lessons.All(l => completedLessonIds.Contains(l.LessonId)) &&
            (m.QuizModule is null || attemptedModuleQuizIds.Contains(m.QuizModule.QuizModuleId)));
    }
}
