using LearningPlatform.Data;
using LearningPlatform.Models.Identity;
using LearningPlatform.Models.Platform;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Guardian;
using LearningPlatform.ViewModels.Shared;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class GuardianService : IGuardianService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public GuardianService(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<GuardianDashboardViewModel> GetDashboardAsync(string userId)
    {
        var guardian = await _db.Guardians.AsNoTracking().SingleOrDefaultAsync(g => g.UserId == userId);
        if (guardian is null) return new GuardianDashboardViewModel { GuardianName = "Guardian" };

        var linkedChildren = await GetLinkedChildrenSummariesAsync(guardian.GuardianId);
        var verifiedIds = linkedChildren.Where(c => c.IsVerified).Select(c => c.StudentId).ToList();

        var activity = new List<GuardianActivityItemViewModel>();
        if (verifiedIds.Count > 0)
        {
            var recentNotifs = await _db.Notifications.AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(5)
                .ToListAsync();

            foreach (var n in recentNotifs)
            {
                activity.Add(new GuardianActivityItemViewModel
                {
                    ChildName = linkedChildren.FirstOrDefault(c => c.IsVerified)?.FullName ?? "Student",
                    Title = n.Title,
                    Details = n.Message,
                    TimeAgo = n.CreatedAt.ToString("dd MMM yyyy, HH:mm")
                });
            }
        }

        return new GuardianDashboardViewModel
        {
            GuardianName = guardian.FirstName,
            GuardianPhoneVerified = guardian.PhoneVerified,
            LinkedChildren = linkedChildren,
            RecentActivity = activity
        };
    }

    public async Task<LinkChildViewModel> GetLinkChildAsync(string userId)
    {
        var guardian = await _db.Guardians.AsNoTracking().SingleOrDefaultAsync(g => g.UserId == userId);
        if (guardian is null) return new LinkChildViewModel();

        return new LinkChildViewModel
        {
            GuardianPhoneVerified = guardian.PhoneVerified,
            ExistingLinks = await GetLinkedChildrenSummariesAsync(guardian.GuardianId)
        };
    }

    public async Task<ServiceResult> LinkChildAsync(string userId, LinkChildViewModel model)
    {
        var guardian = await _db.Guardians.SingleOrDefaultAsync(g => g.UserId == userId);
        if (guardian is null) return new(false, "Guardian profile not found.");

        var email = model.StudentEmail?.Trim();
        if (string.IsNullOrWhiteSpace(email))
            return new(false, "Student email address is required.");

        var normalizedEmail = email.ToUpperInvariant();
        var student = await _db.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.User.NormalizedEmail == normalizedEmail ||
                                      (s.User.Email != null && s.User.Email.ToLower() == email.ToLower()));

        if (student is null)
            return new(false, "No matching student account found for that email address.");

        if (!string.IsNullOrWhiteSpace(model.StudentPhoneNumber))
        {
            var phone = model.StudentPhoneNumber.Trim();
            if (!string.Equals(student.PhoneNumber?.Trim(), phone, StringComparison.Ordinal))
                return new(false, "The provided phone number does not match that student account.");
        }

        var exists = await _db.Monitorships
            .AnyAsync(m => m.GuardianId == guardian.GuardianId && m.StudentId == student.StudentId);
        if (exists)
            return new(false, "A link request for this student already exists.");

        _db.Monitorships.Add(new Monitorship
        {
            GuardianId = guardian.GuardianId,
            StudentId = student.StudentId,
            IsVerified = false,
            CreatedAt = DateTime.UtcNow
        });

        _db.Notifications.Add(new Notification
        {
            UserId = student.UserId,
            Title = "Guardian Link Request",
            Message = $"{guardian.FirstName} {guardian.SecondName} requested to link with your student account. Review and approve or reject in your Profile.",
            TargetUrl = "/Student/Profile",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return new(true);
    }

    public async Task<GuardianAccessResult<ChildAcademicOverviewViewModel>> GetChildOverviewAsync(string userId, int studentId)
    {
        var guardian = await _db.Guardians.AsNoTracking().SingleOrDefaultAsync(g => g.UserId == userId);
        if (guardian is null) return new(false, null);

        var isVerifiedLink = await _db.Monitorships.AsNoTracking()
            .AnyAsync(m => m.GuardianId == guardian.GuardianId && m.StudentId == studentId && m.IsVerified);
        if (!isVerifiedLink) return new(false, null);

        var student = await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.StudentId == studentId);
        if (student is null) return new(false, null);

        var courses = await BuildCourseProgressAsync(studentId);
        var grades = await BuildGradesAsync(studentId, "All");
        var completedLessons = await _db.LessonProgresses.AsNoTracking()
            .CountAsync(lp => lp.StudentId == studentId && lp.VideoCompleted);

        return new(true, new ChildAcademicOverviewViewModel
        {
            StudentId = student.StudentId,
            StudentName = $"{student.FirstName} {student.SecondName}",
            StudyYear = student.StudyYear,
            School = student.School,
            EnrolledCoursesCount = courses.Count,
            OverallProgressPercent = courses.Count > 0 ? Math.Round(courses.Average(c => c.ProgressPercent), 0) : 0,
            CompletedLessonsCount = completedLessons,
            PendingGradesCount = grades.Count(g => g.IsPendingManualGrading),
            Courses = courses,
            RecentGrades = grades.Take(5).ToList()
        });
    }

    public async Task<GuardianAccessResult<GuardianCoursesProgressViewModel>> GetCoursesProgressAsync(string userId, int? studentId)
    {
        var guardian = await _db.Guardians.AsNoTracking().SingleOrDefaultAsync(g => g.UserId == userId);
        if (guardian is null) return new(false, null);

        var verifiedChildren = (await GetLinkedChildrenSummariesAsync(guardian.GuardianId))
            .Where(c => c.IsVerified)
            .ToList();

        if (studentId.HasValue && !verifiedChildren.Any(c => c.StudentId == studentId.Value))
            return new(false, null); // NFR-SEC-07: deny unlinked/unverified child

        var selectedId = studentId ?? verifiedChildren.FirstOrDefault()?.StudentId;
        var courses = selectedId.HasValue ? await BuildCourseProgressAsync(selectedId.Value) : new();

        return new(true, new GuardianCoursesProgressViewModel
        {
            SelectedStudentId = selectedId,
            LinkedChildren = verifiedChildren,
            Courses = courses
        });
    }

    public async Task<GuardianAccessResult<GuardianGradesViewModel>> GetGradesAsync(string userId, int? studentId, string? filter)
    {
        var guardian = await _db.Guardians.AsNoTracking().SingleOrDefaultAsync(g => g.UserId == userId);
        if (guardian is null) return new(false, null);

        var verifiedChildren = (await GetLinkedChildrenSummariesAsync(guardian.GuardianId))
            .Where(c => c.IsVerified)
            .ToList();

        if (studentId.HasValue && !verifiedChildren.Any(c => c.StudentId == studentId.Value))
            return new(false, null); // NFR-SEC-07

        var selectedId = studentId ?? verifiedChildren.FirstOrDefault()?.StudentId;
        var activeFilter = string.IsNullOrWhiteSpace(filter) ? "All" : filter;
        var grades = selectedId.HasValue ? await BuildGradesAsync(selectedId.Value, activeFilter) : new();

        return new(true, new GuardianGradesViewModel
        {
            SelectedStudentId = selectedId,
            AssessmentFilter = activeFilter,
            LinkedChildren = verifiedChildren,
            Grades = grades
        });
    }

    public async Task<GuardianNotificationsViewModel> GetNotificationsAsync(string userId)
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

        return new GuardianNotificationsViewModel { UnreadCount = items.Count(i => !i.IsRead), Notifications = items };
    }

    public async Task MarkAllNotificationsReadAsync(string userId)
    {
        await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
    }

    public async Task<GuardianProfileViewModel?> GetProfileAsync(string userId)
    {
        var guardian = await _db.Guardians.AsNoTracking().SingleOrDefaultAsync(g => g.UserId == userId);
        if (guardian is null) return null;
        var user = await _userManager.FindByIdAsync(userId);

        return new GuardianProfileViewModel
        {
            FirstName = guardian.FirstName,
            SecondName = guardian.SecondName,
            PhoneNumber = guardian.PhoneNumber ?? string.Empty,
            PhoneVerified = guardian.PhoneVerified,
            Email = user?.Email ?? string.Empty
        };
    }

    public async Task<ServiceResult> UpdateProfileAsync(string userId, GuardianProfileViewModel model)
    {
        var guardian = await _db.Guardians.SingleOrDefaultAsync(g => g.UserId == userId);
        if (guardian is null) return new(false, "Guardian profile not found.");

        var newPhone = model.PhoneNumber.Trim();
        var phoneChanged = !string.Equals(guardian.PhoneNumber, newPhone, StringComparison.Ordinal);

        guardian.FirstName = model.FirstName.Trim();
        guardian.SecondName = model.SecondName.Trim();
        guardian.PhoneNumber = newPhone;
        if (phoneChanged)
        {
            guardian.PhoneVerified = false;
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

    private async Task<List<LinkedChildSummaryViewModel>> GetLinkedChildrenSummariesAsync(int guardianId)
    {
        var links = await _db.Monitorships.AsNoTracking()
            .Where(m => m.GuardianId == guardianId)
            .Include(m => m.Student)
            .OrderByDescending(m => m.IsVerified)
            .ThenBy(m => m.Student.FirstName)
            .ToListAsync();

        var result = new List<LinkedChildSummaryViewModel>();
        foreach (var l in links)
        {
            if (!l.IsVerified)
            {
                result.Add(new LinkedChildSummaryViewModel
                {
                    StudentId = l.StudentId,
                    FullName = $"{l.Student.FirstName} {l.Student.SecondName}",
                    StudyYear = l.Student.StudyYear,
                    School = l.Student.School,
                    IsVerified = false
                });
                continue;
            }

            var courses = await BuildCourseProgressAsync(l.StudentId);
            var grades = await BuildGradesAsync(l.StudentId, "All");
            var graded = grades.Where(g => !g.IsPendingManualGrading && g.Grade.HasValue && g.MaxGrade > 0).ToList();

            result.Add(new LinkedChildSummaryViewModel
            {
                StudentId = l.StudentId,
                FullName = $"{l.Student.FirstName} {l.Student.SecondName}",
                StudyYear = l.Student.StudyYear,
                School = l.Student.School,
                IsVerified = true,
                EnrolledCoursesCount = courses.Count,
                OverallProgressPercent = courses.Count > 0 ? Math.Round(courses.Average(c => c.ProgressPercent), 0) : 0,
                AverageGradePercent = graded.Count > 0 ? Math.Round(graded.Average(g => (double)(g.Grade!.Value * 100m / g.MaxGrade)), 0) : null
            });
        }
        return result;
    }

    private async Task<List<GuardianCourseProgressItemViewModel>> BuildCourseProgressAsync(int studentId)
    {
        var enrollments = await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == studentId && e.AccessStatus)
            .Include(e => e.Course).ThenInclude(c => c.Teacher)
            .Include(e => e.Course).ThenInclude(c => c.Modules).ThenInclude(m => m.Lessons)
            .ToListAsync();

        var completedLessonIds = (await _db.LessonProgresses.AsNoTracking()
            .Where(lp => lp.StudentId == studentId && lp.VideoCompleted)
            .Select(lp => lp.LessonId)
            .ToListAsync()).ToHashSet();

        var items = new List<GuardianCourseProgressItemViewModel>();
        foreach (var e in enrollments)
        {
            var c = e.Course;
            var allLessonIds = c.Modules.SelectMany(m => m.Lessons).Select(l => l.LessonId).ToList();
            var doneCount = allLessonIds.Count(id => completedLessonIds.Contains(id));
            var completedMods = c.Modules.Count(m => m.Lessons.Count > 0 && m.Lessons.All(l => completedLessonIds.Contains(l.LessonId)));

            var lastAccessed = allLessonIds.Count > 0
                ? await _db.LessonProgresses.AsNoTracking()
                    .Where(lp => lp.StudentId == studentId && allLessonIds.Contains(lp.LessonId))
                    .OrderByDescending(lp => lp.LastAccessed)
                    .Select(lp => (DateTime?)lp.LastAccessed)
                    .FirstOrDefaultAsync()
                : null;

            items.Add(new GuardianCourseProgressItemViewModel
            {
                CourseId = c.CourseId,
                CourseName = c.Name,
                TeacherName = $"{c.Teacher.FirstName} {c.Teacher.SecondName}",
                Grade = c.Grade,
                Term = c.Term,
                ProgressPercent = allLessonIds.Count > 0 ? Math.Round(doneCount * 100.0 / allLessonIds.Count, 0) : 0,
                CompletedModules = completedMods,
                TotalModules = c.Modules.Count,
                LastAccessed = lastAccessed ?? e.Date
            });
        }
        return items;
    }

    private async Task<List<GuardianGradeItemViewModel>> BuildGradesAsync(int studentId, string filter)
    {
        var list = new List<GuardianGradeItemViewModel>();

        if (filter is "All" or "Quizzes")
        {
            var attempts = await _db.QuizAttempts.AsNoTracking()
                .Where(a => a.StudentId == studentId)
                .Include(a => a.QuizModule).ThenInclude(qm => qm!.Module).ThenInclude(m => m.Course)
                .Include(a => a.QuizLesson).ThenInclude(ql => ql!.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
                .Include(a => a.Answers)
                .ToListAsync();

            foreach (var a in attempts)
            {
                var isMod = a.QuizModuleId.HasValue;
                var pending = a.Answers.Any(x => x.WrittenQuestionId.HasValue && !x.MarksAwarded.HasValue);
                list.Add(new GuardianGradeItemViewModel
                {
                    Title = isMod ? a.QuizModule!.Title : a.QuizLesson!.Title,
                    CourseName = isMod ? a.QuizModule!.Module.Course.Name : a.QuizLesson!.Lesson.Module.Course.Name,
                    AssessmentType = "Quiz",
                    Grade = pending ? null : a.Grade,
                    MaxGrade = isMod ? a.QuizModule!.TotalMarks : a.QuizLesson!.TotalMarks,
                    IsPendingManualGrading = pending,
                    Feedback = a.Feedback,
                    Date = a.SubmittedAt ?? a.StartedAt
                });
            }
        }

        if (filter is "All" or "Assignments")
        {
            var subs = await _db.AssignmentSubmissions.AsNoTracking()
                .Where(s => s.StudentId == studentId)
                .Include(s => s.Assignment).ThenInclude(a => a.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
                .ToListAsync();

            foreach (var s in subs)
            {
                list.Add(new GuardianGradeItemViewModel
                {
                    Title = s.Assignment.Title,
                    CourseName = s.Assignment.Lesson.Module.Course.Name,
                    AssessmentType = "Assignment",
                    Grade = s.Grade,
                    MaxGrade = s.Assignment.MaxGrade,
                    IsPendingManualGrading = s.Status != "Graded",
                    Feedback = s.Feedback,
                    Date = s.SubmittedAt
                });
            }
        }

        return list.OrderByDescending(g => g.Date).ToList();
    }
}
