using LearningPlatform.Data;
using LearningPlatform.Models.Platform;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Teacher;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class TeacherGradingService : ITeacherGradingService
{
    private readonly ApplicationDbContext _db;

    public TeacherGradingService(ApplicationDbContext db) => _db = db;

    public async Task<AssignmentSubmissionsQueueViewModel> GetAssignmentSubmissionsAsync(string userId, string? statusFilter)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        var filter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;
        if (teacher is null) return new AssignmentSubmissionsQueueViewModel { StatusFilter = filter };

        var query = _db.AssignmentSubmissions.AsNoTracking()
            .Where(s => s.Assignment.Lesson.Module.Course.TeacherId == teacher.TeacherId)
            .Include(s => s.Student)
            .Include(s => s.Assignment).ThenInclude(a => a.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
            .AsQueryable();

        if (!string.Equals(filter, "All", StringComparison.OrdinalIgnoreCase))
            query = query.Where(s => s.Status == filter);

        var items = await query
            .OrderBy(s => s.Status == "Submitted" ? 0 : 1)
            .ThenByDescending(s => s.SubmittedAt)
            .Select(s => new AssignmentSubmissionQueueItemViewModel
            {
                SubmissionId = s.SubmissionId,
                StudentName = s.Student.FirstName + " " + s.Student.SecondName,
                CourseName = s.Assignment.Lesson.Module.Course.Name,
                AssignmentTitle = s.Assignment.Title,
                Status = s.Status,
                Grade = s.Grade,
                MaxGrade = s.Assignment.MaxGrade,
                SubmittedAt = s.SubmittedAt
            })
            .ToListAsync();

        var writtenAttempts = await _db.QuizAttempts.AsNoTracking()
            .Where(a => a.Answers.Any(ans => ans.WrittenQuestionId != null) &&
                ((a.QuizModule != null && a.QuizModule.Module.Course.TeacherId == teacher.TeacherId) ||
                 (a.QuizLesson != null && a.QuizLesson.Lesson.Module.Course.TeacherId == teacher.TeacherId)))
            .Include(a => a.Student)
            .Include(a => a.QuizModule).ThenInclude(qm => qm!.Module).ThenInclude(m => m.Course)
            .Include(a => a.QuizLesson).ThenInclude(ql => ql!.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
            .Include(a => a.Answers)
            .OrderByDescending(a => a.SubmittedAt ?? a.StartedAt)
            .ToListAsync();

        var allQuizItems = writtenAttempts.Select(a =>
        {
            var isModule = a.QuizModuleId.HasValue;
            var pendingWritten = a.Answers.Count(ans => ans.WrittenQuestionId.HasValue && !ans.MarksAwarded.HasValue);
            var status = pendingWritten > 0 ? "Submitted" : "Graded";
            var totalMarks = isModule ? a.QuizModule!.TotalMarks : a.QuizLesson!.TotalMarks;
            var scoreDisplay = pendingWritten > 0
                ? $"Pending ({pendingWritten} written)"
                : (a.Grade.HasValue ? $"{a.Grade:0.##} / {totalMarks:0.##}" : "—");

            return new QuizSubmissionQueueItemViewModel
            {
                AttemptId = a.AttemptId,
                StudentName = $"{a.Student.FirstName} {a.Student.SecondName}",
                CourseTitle = isModule ? a.QuizModule!.Module.Course.Name : a.QuizLesson!.Lesson.Module.Course.Name,
                QuizTitle = isModule ? a.QuizModule!.Title : a.QuizLesson!.Title,
                QuizType = isModule ? "Module Quiz" : "Lesson Quiz",
                SubmittedAt = a.SubmittedAt ?? a.StartedAt,
                Status = status,
                ScoreDisplay = scoreDisplay,
                PendingWrittenCount = pendingWritten
            };
        }).ToList();

        var firstPendingQuizAttemptId = allQuizItems
            .Where(q => q.Status == "Submitted")
            .OrderBy(q => q.SubmittedAt)
            .Select(q => (int?)q.AttemptId)
            .FirstOrDefault();

        var filteredQuizItems = string.Equals(filter, "All", StringComparison.OrdinalIgnoreCase)
            ? allQuizItems
            : allQuizItems.Where(q => string.Equals(q.Status, filter, StringComparison.OrdinalIgnoreCase)).ToList();

        filteredQuizItems = filteredQuizItems
            .OrderBy(q => q.Status == "Submitted" ? 0 : 1)
            .ThenByDescending(q => q.SubmittedAt)
            .ToList();

        return new AssignmentSubmissionsQueueViewModel
        {
            StatusFilter = filter,
            FirstPendingQuizAttemptId = firstPendingQuizAttemptId,
            Submissions = items,
            QuizSubmissions = filteredQuizItems
        };
    }

    public async Task<GradeAssignmentViewModel?> GetGradeAssignmentAsync(string userId, int submissionId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;

        var s = await _db.AssignmentSubmissions.AsNoTracking()
            .Include(x => x.Student)
            .Include(x => x.Assignment).ThenInclude(a => a.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
            .FirstOrDefaultAsync(x => x.SubmissionId == submissionId && x.Assignment.Lesson.Module.Course.TeacherId == teacher.TeacherId);

        if (s is null) return null;

        return new GradeAssignmentViewModel
        {
            SubmissionId = s.SubmissionId,
            StudentName = $"{s.Student.FirstName} {s.Student.SecondName}",
            CourseName = s.Assignment.Lesson.Module.Course.Name,
            AssignmentTitle = s.Assignment.Title,
            SubmissionContentUrl = s.SubmissionContentUrl,
            SubmittedAt = s.SubmittedAt,
            MaxGrade = s.Assignment.MaxGrade,
            Grade = s.Grade ?? 0,
            Feedback = s.Feedback
        };
    }

    public async Task<ServiceResult> SaveAssignmentGradeAsync(string userId, GradeAssignmentViewModel model)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        var s = await _db.AssignmentSubmissions
            .Include(x => x.Student)
            .Include(x => x.Assignment).ThenInclude(a => a.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
            .FirstOrDefaultAsync(x => x.SubmissionId == model.SubmissionId && x.Assignment.Lesson.Module.Course.TeacherId == teacher.TeacherId);

        if (s is null) return new(false, "Submission not found or access denied.");

        if (model.Grade < 0 || model.Grade > s.Assignment.MaxGrade)
            return new(false, $"Grade must be between 0 and {s.Assignment.MaxGrade:0.##}.");

        s.Grade = model.Grade;
        s.Feedback = model.Feedback?.Trim();
        s.Status = "Graded";
        s.GradedAt = DateTime.UtcNow;

        await NotifyStudentAndGuardiansAsync(
            s.StudentId,
            s.Student.UserId,
            $"{s.Student.FirstName} {s.Student.SecondName}",
            "Assignment graded",
            $"{s.Assignment.Lesson.Module.Course.Name} · {s.Assignment.Title}: {s.Grade:0.##} / {s.Assignment.MaxGrade:0.##}.",
            "/Student/Grades",
            $"/Guardian/Grades/{s.StudentId}");

        await _db.SaveChangesAsync();
        return new(true);
    }

    public async Task<ManualQuizGradingViewModel?> GetManualQuizGradingAsync(string userId, int? attemptId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;

        int targetAttemptId;
        if (attemptId.HasValue)
        {
            targetAttemptId = attemptId.Value;
        }
        else
        {
            var nextPending = await _db.QuizAttemptAnswers.AsNoTracking()
                .Where(a => a.WrittenQuestionId != null && a.MarksAwarded == null &&
                    ((a.Attempt.QuizModule != null && a.Attempt.QuizModule.Module.Course.TeacherId == teacher.TeacherId) ||
                     (a.Attempt.QuizLesson != null && a.Attempt.QuizLesson.Lesson.Module.Course.TeacherId == teacher.TeacherId)))
                .OrderBy(a => a.Attempt.SubmittedAt)
                .Select(a => (int?)a.AttemptId)
                .FirstOrDefaultAsync();

            if (!nextPending.HasValue) return null;
            targetAttemptId = nextPending.Value;
        }

        var attempt = await _db.QuizAttempts.AsNoTracking()
            .Include(a => a.Student)
            .Include(a => a.QuizModule).ThenInclude(qm => qm!.Module).ThenInclude(m => m.Course)
            .Include(a => a.QuizLesson).ThenInclude(ql => ql!.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
            .Include(a => a.Answers).ThenInclude(ans => ans.WrittenQuestion)
            .FirstOrDefaultAsync(a => a.AttemptId == targetAttemptId &&
                ((a.QuizModule != null && a.QuizModule.Module.Course.TeacherId == teacher.TeacherId) ||
                 (a.QuizLesson != null && a.QuizLesson.Lesson.Module.Course.TeacherId == teacher.TeacherId)));

        if (attempt is null) return null;

        var isModule = attempt.QuizModuleId.HasValue;
        var mcqScore = attempt.Answers.Where(a => a.McqId.HasValue).Sum(a => a.MarksAwarded ?? 0m);
        var writtenItems = attempt.Answers
            .Where(a => a.WrittenQuestionId.HasValue && a.WrittenQuestion is not null)
            .OrderBy(a => a.WrittenQuestion!.QuestionOrder)
            .Select(a => new WrittenAnswerGradeItemViewModel
            {
                AnswerId = a.AnswerId,
                QuestionText = a.WrittenQuestion!.QuestionText,
                StudentAnswerText = a.WrittenAnswerText ?? string.Empty,
                MaxMarks = a.WrittenQuestion.Marks,
                MarksAwarded = a.MarksAwarded ?? 0m
            })
            .ToList();

        return new ManualQuizGradingViewModel
        {
            AttemptId = attempt.AttemptId,
            StudentName = $"{attempt.Student.FirstName} {attempt.Student.SecondName}",
            QuizTitle = isModule ? attempt.QuizModule!.Title : attempt.QuizLesson!.Title,
            QuizType = isModule ? "Module" : "Lesson",
            AutoGradedMcqScore = mcqScore,
            TotalMarks = isModule ? attempt.QuizModule!.TotalMarks : attempt.QuizLesson!.TotalMarks,
            WrittenAnswers = writtenItems,
            Feedback = attempt.Feedback
        };
    }

    public async Task<ServiceResult> SaveManualQuizGradeAsync(string userId, ManualQuizGradingViewModel model)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        var attempt = await _db.QuizAttempts
            .Include(a => a.Student)
            .Include(a => a.QuizModule).ThenInclude(qm => qm!.Module).ThenInclude(m => m.Course)
            .Include(a => a.QuizLesson).ThenInclude(ql => ql!.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
            .Include(a => a.Answers).ThenInclude(ans => ans.WrittenQuestion)
            .FirstOrDefaultAsync(a => a.AttemptId == model.AttemptId &&
                ((a.QuizModule != null && a.QuizModule.Module.Course.TeacherId == teacher.TeacherId) ||
                 (a.QuizLesson != null && a.QuizLesson.Lesson.Module.Course.TeacherId == teacher.TeacherId)));

        if (attempt is null) return new(false, "Quiz attempt not found or access denied.");

        foreach (var item in model.WrittenAnswers)
        {
            var ans = attempt.Answers.FirstOrDefault(a => a.AnswerId == item.AnswerId && a.WrittenQuestion != null);
            if (ans is null) continue;
            if (item.MarksAwarded < 0 || item.MarksAwarded > ans.WrittenQuestion!.Marks)
                return new(false, $"Marks for written question must be between 0 and {ans.WrittenQuestion.Marks:0.##}.");
            ans.MarksAwarded = item.MarksAwarded;
        }

        var isModule = attempt.QuizModuleId.HasValue;
        var quizTitle = isModule ? attempt.QuizModule!.Title : attempt.QuizLesson!.Title;
        var totalMarks = isModule ? attempt.QuizModule!.TotalMarks : attempt.QuizLesson!.TotalMarks;

        var mcqSum = attempt.Answers.Where(a => a.McqId.HasValue).Sum(a => a.MarksAwarded ?? 0m);
        var writtenSum = attempt.Answers.Where(a => a.WrittenQuestionId.HasValue).Sum(a => a.MarksAwarded ?? 0m);
        var computedGrade = mcqSum + writtenSum;
        if (computedGrade > totalMarks)
            return new(false, $"Total awarded grade ({computedGrade:0.##}) cannot exceed the quiz total marks ({totalMarks:0.##}).");

        attempt.Grade = computedGrade;
        attempt.Feedback = model.Feedback?.Trim();

        await NotifyStudentAndGuardiansAsync(
            attempt.StudentId,
            attempt.Student.UserId,
            $"{attempt.Student.FirstName} {attempt.Student.SecondName}",
            "Quiz graded",
            $"{quizTitle}: {attempt.Grade:0.##} / {totalMarks:0.##}.",
            $"/Student/Assessments/QuizResult/{attempt.AttemptId}",
            $"/Guardian/Grades/{attempt.StudentId}");

        await _db.SaveChangesAsync();
        return new(true);
    }

    private async Task NotifyStudentAndGuardiansAsync(
        int studentId,
        string studentUserId,
        string studentFullName,
        string title,
        string message,
        string studentUrl,
        string guardianUrl)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = studentUserId,
            Title = title,
            Message = message,
            TargetUrl = studentUrl,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });

        var guardianUserIds = await _db.Monitorships.AsNoTracking()
            .Where(m => m.StudentId == studentId && m.IsVerified)
            .Select(m => m.Guardian.UserId)
            .ToListAsync();

        foreach (var gUserId in guardianUserIds)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = gUserId,
                Title = $"{title} ({studentFullName})",
                Message = message,
                TargetUrl = guardianUrl,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            });
        }
    }
}
