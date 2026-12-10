using LearningPlatform.Data;
using LearningPlatform.Models.Progress;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Student;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class StudentAssessmentService : IStudentAssessmentService
{
    private readonly ApplicationDbContext _db;

    public StudentAssessmentService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<LearningAccessResult<TakeQuizViewModel>> GetTakeQuizAsync(string userId, int quizId, string quizType)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null)
            return new(false, false, "Student profile not found.", null);

        var isModule = !string.Equals(quizType, "Lesson", StringComparison.OrdinalIgnoreCase);

        if (isModule)
        {
            var quiz = await _db.QuizModules.AsNoTracking()
                .Include(q => q.Module).ThenInclude(m => m.Course)
                .Include(q => q.Module).ThenInclude(m => m.Lessons)
                .Include(q => q.Mcqs).ThenInclude(m => m.Choices)
                .Include(q => q.WrittenQuestions)
                .FirstOrDefaultAsync(q => q.QuizModuleId == quizId);

            if (quiz is null) return new(false, true, "Module quiz not found.", null);

            var enrolled = await _db.ModuleEnrollments.AsNoTracking()
                .AnyAsync(me => me.StudentId == student.StudentId && me.ModuleId == quiz.ModuleId && me.AccessStatus);
            if (!enrolled) return new(false, false, "You are not enrolled in this module.", null);

            // Gate check: all lessons in module must have VideoCompleted == true
            var lessonIds = quiz.Module.Lessons.Select(l => l.LessonId).ToList();
            if (lessonIds.Count > 0)
            {
                var doneCount = await _db.LessonProgresses.AsNoTracking()
                    .CountAsync(lp => lp.StudentId == student.StudentId && lessonIds.Contains(lp.LessonId) && lp.VideoCompleted);
                if (doneCount < lessonIds.Count)
                    return new(false, false, "Watch all lesson videos in this module to unlock the Mandatory Module Quiz.", null);
            }

            var existingAttempts = await _db.QuizAttempts.AsNoTracking()
                .CountAsync(a => a.StudentId == student.StudentId && a.QuizModuleId == quizId);
            if (quiz.MaxAttempts.HasValue && existingAttempts >= quiz.MaxAttempts.Value)
                return new(false, false, $"Maximum attempts ({quiz.MaxAttempts.Value}) reached for this quiz.", null);

            var questions = BuildQuestionInputs(quiz.Mcqs, quiz.WrittenQuestions);

            return new(true, false, null, new TakeQuizViewModel
            {
                QuizId = quiz.QuizModuleId,
                QuizType = "Module",
                Title = quiz.Title,
                CourseName = quiz.Module.Course.Name,
                TotalMarks = quiz.TotalMarks,
                AttemptNumber = existingAttempts + 1,
                MaxAttempts = quiz.MaxAttempts,
                ReturnModuleId = quiz.ModuleId,
                Questions = questions
            });
        }
        else
        {
            var quiz = await _db.QuizLessons.AsNoTracking()
                .Include(q => q.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
                .Include(q => q.Mcqs).ThenInclude(m => m.Choices)
                .Include(q => q.WrittenQuestions)
                .FirstOrDefaultAsync(q => q.QuizLessonId == quizId);

            if (quiz is null) return new(false, true, "Lesson quiz not found.", null);

            var enrolled = await _db.ModuleEnrollments.AsNoTracking()
                .AnyAsync(me => me.StudentId == student.StudentId && me.ModuleId == quiz.Lesson.ModuleId && me.AccessStatus);
            if (!enrolled) return new(false, false, "You are not enrolled in this module.", null);

            var videoDone = await _db.LessonProgresses.AsNoTracking()
                .AnyAsync(lp => lp.StudentId == student.StudentId && lp.LessonId == quiz.LessonId && lp.VideoCompleted);
            if (!videoDone)
                return new(false, false, "Start playing the lesson video first to unlock this quiz.", null);

            var existingAttempts = await _db.QuizAttempts.AsNoTracking()
                .CountAsync(a => a.StudentId == student.StudentId && a.QuizLessonId == quizId);
            if (quiz.MaxAttempts.HasValue && existingAttempts >= quiz.MaxAttempts.Value)
                return new(false, false, $"Maximum attempts ({quiz.MaxAttempts.Value}) reached for this quiz.", null);

            var questions = BuildQuestionInputs(quiz.Mcqs, quiz.WrittenQuestions);

            return new(true, false, null, new TakeQuizViewModel
            {
                QuizId = quiz.QuizLessonId,
                QuizType = "Lesson",
                Title = quiz.Title,
                CourseName = quiz.Lesson.Module.Course.Name,
                TotalMarks = quiz.TotalMarks,
                AttemptNumber = existingAttempts + 1,
                MaxAttempts = quiz.MaxAttempts,
                ReturnModuleId = quiz.Lesson.ModuleId,
                Questions = questions
            });
        }
    }

    public async Task<ServiceResult> SubmitQuizAsync(string userId, TakeQuizViewModel model)
    {
        var student = await _db.Students.SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null)
            return new(false, "Student profile not found.");

        var isModule = !string.Equals(model.QuizType, "Lesson", StringComparison.OrdinalIgnoreCase);

        // Re-verify gate & max attempts server-side
        var access = await GetTakeQuizAsync(userId, model.QuizId, model.QuizType);
        if (!access.Allowed)
            return new(false, access.DenialReason ?? "Cannot submit this quiz.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var existingAttempts = isModule
                ? await _db.QuizAttempts.CountAsync(a => a.StudentId == student.StudentId && a.QuizModuleId == model.QuizId)
                : await _db.QuizAttempts.CountAsync(a => a.StudentId == student.StudentId && a.QuizLessonId == model.QuizId);

            var mcqs = isModule
                ? await _db.Mcqs.Include(m => m.Choices).Where(m => m.QuizModuleId == model.QuizId).ToListAsync()
                : await _db.Mcqs.Include(m => m.Choices).Where(m => m.QuizLessonId == model.QuizId).ToListAsync();

            var writtens = isModule
                ? await _db.QuestionWrittens.Where(w => w.QuizModuleId == model.QuizId).ToListAsync()
                : await _db.QuestionWrittens.Where(w => w.QuizLessonId == model.QuizId).ToListAsync();

            var attempt = new QuizAttempt
            {
                StudentId = student.StudentId,
                QuizModuleId = isModule ? model.QuizId : null,
                QuizLessonId = isModule ? null : model.QuizId,
                AttemptNumber = existingAttempts + 1,
                StartedAt = DateTime.UtcNow,
                SubmittedAt = DateTime.UtcNow
            };
            _db.QuizAttempts.Add(attempt);
            await _db.SaveChangesAsync();

            decimal mcqScore = 0;
            foreach (var qInput in model.Questions)
            {
                if (qInput.QuestionType == "MCQ")
                {
                    var mcq = mcqs.FirstOrDefault(m => m.McqId == qInput.QuestionId);
                    if (mcq is null) continue;

                    var chosen = mcq.Choices.FirstOrDefault(c => c.ChoiceText == qInput.SelectedAnswer);
                    var awarded = chosen is { IsCorrect: true } ? mcq.Marks : 0m;
                    mcqScore += awarded;

                    _db.QuizAttemptAnswers.Add(new QuizAttemptAnswer
                    {
                        AttemptId = attempt.AttemptId,
                        McqId = mcq.McqId,
                        SelectedChoiceId = chosen?.ChoiceId,
                        MarksAwarded = awarded
                    });
                }
                else
                {
                    var w = writtens.FirstOrDefault(x => x.WrittenQuestionId == qInput.QuestionId);
                    if (w is null) continue;

                    _db.QuizAttemptAnswers.Add(new QuizAttemptAnswer
                    {
                        AttemptId = attempt.AttemptId,
                        WrittenQuestionId = w.WrittenQuestionId,
                        WrittenAnswerText = qInput.SelectedAnswer,
                        MarksAwarded = null // pending manual grading
                    });
                }
            }

            attempt.Grade = mcqScore;
            attempt.Feedback = writtens.Count > 0
                ? $"Auto-graded MCQ score: {mcqScore:0.##}. Written answers are awaiting manual grading."
                : "Auto-graded upon submission.";

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, CreatedId: attempt.AttemptId);
        }
        catch
        {
            await tx.RollbackAsync();
            return new(false, "Could not save your quiz attempt. Please try again.");
        }
    }

    public async Task<QuizResultViewModel?> GetQuizResultAsync(string userId, int attemptId)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return null;

        var attempt = await _db.QuizAttempts.AsNoTracking()
            .Include(a => a.QuizModule)
            .Include(a => a.QuizLesson).ThenInclude(ql => ql!.Lesson)
            .Include(a => a.Answers)
            .FirstOrDefaultAsync(a => a.AttemptId == attemptId && a.StudentId == student.StudentId);

        if (attempt is null) return null;

        var isModule = attempt.QuizModuleId.HasValue;
        var pendingManual = attempt.Answers.Any(a => a.WrittenQuestionId.HasValue && !a.MarksAwarded.HasValue);

        return new QuizResultViewModel
        {
            AttemptId = attempt.AttemptId,
            QuizTitle = isModule ? attempt.QuizModule!.Title : attempt.QuizLesson!.Title,
            QuizType = isModule ? "Module" : "Lesson",
            AttemptNumber = attempt.AttemptNumber,
            Grade = attempt.Grade,
            TotalMarks = isModule ? attempt.QuizModule!.TotalMarks : attempt.QuizLesson!.TotalMarks,
            HasPendingManualGrading = pendingManual,
            Feedback = attempt.Feedback,
            SubmittedAt = attempt.SubmittedAt ?? attempt.StartedAt,
            ReturnModuleId = isModule ? attempt.QuizModule!.ModuleId : attempt.QuizLesson!.Lesson.ModuleId
        };
    }

    public async Task<LearningAccessResult<AssignmentSubmissionViewModel>> GetAssignmentAsync(string userId, int assignmentId)
    {
        var student = await _db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return new(false, false, "Student profile not found.", null);

        var assignment = await _db.Assignments.AsNoTrackingWithIdentityResolution()
            .Include(a => a.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
            .Include(a => a.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Lessons)
            .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId);

        if (assignment is null) return new(false, true, "Assignment not found.", null);

        var enrolled = await _db.ModuleEnrollments.AsNoTracking()
            .AnyAsync(me => me.StudentId == student.StudentId && me.ModuleId == assignment.Lesson.ModuleId && me.AccessStatus);
        if (!enrolled) return new(false, false, "You are not enrolled in this module.", null);

        var videoDone = await _db.LessonProgresses.AsNoTracking()
            .AnyAsync(lp => lp.StudentId == student.StudentId && lp.LessonId == assignment.LessonId && lp.VideoCompleted);
        if (!videoDone)
            return new(false, false, "Start playing the lesson video first to unlock this assignment.", null);

        var latest = await _db.AssignmentSubmissions.AsNoTracking()
            .Where(s => s.StudentId == student.StudentId && s.AssignmentId == assignmentId)
            .OrderByDescending(s => s.SubmittedAt)
            .FirstOrDefaultAsync();

        var orderedLessons = assignment.Lesson.Module.Lessons.OrderBy(l => l.LessonOrder).ToList();
        var idx = orderedLessons.FindIndex(l => l.LessonId == assignment.LessonId);
        var nextLessonId = idx >= 0 && idx < orderedLessons.Count - 1 ? (int?)orderedLessons[idx + 1].LessonId : null;

        return new(true, false, null, new AssignmentSubmissionViewModel
        {
            AssignmentId = assignment.AssignmentId,
            Title = assignment.Title,
            CourseName = assignment.Lesson.Module.Course.Name,
            Instructions = assignment.Instructions,
            MaxGrade = assignment.MaxGrade,
            Status = latest?.Status ?? "Not Submitted",
            SubmissionContentUrl = latest?.SubmissionContentUrl ?? string.Empty,
            Grade = latest?.Grade,
            Feedback = latest?.Feedback,
            SubmittedAt = latest?.SubmittedAt,
            NextLessonId = nextLessonId,
            ModuleId = assignment.Lesson.ModuleId
        });
    }

    public async Task<ServiceResult> SubmitAssignmentAsync(string userId, AssignmentSubmissionViewModel model)
    {
        var student = await _db.Students.SingleOrDefaultAsync(s => s.UserId == userId);
        if (student is null) return new(false, "Student profile not found.");

        var access = await GetAssignmentAsync(userId, model.AssignmentId);
        if (!access.Allowed) return new(false, access.DenialReason ?? "Cannot submit this assignment.");

        _db.AssignmentSubmissions.Add(new AssignmentSubmission
        {
            AssignmentId = model.AssignmentId,
            StudentId = student.StudentId,
            SubmissionContentUrl = model.SubmissionContentUrl.Trim(),
            Status = "Submitted",
            SubmittedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return new(true);
    }

    private static List<QuizQuestionInputViewModel> BuildQuestionInputs(
        ICollection<Models.Assessments.Mcq> mcqs,
        ICollection<Models.Assessments.QuestionWritten> writtens)
    {
        var list = new List<QuizQuestionInputViewModel>();
        foreach (var m in mcqs)
        {
            list.Add(new QuizQuestionInputViewModel
            {
                QuestionId = m.McqId,
                Order = m.QuestionOrder,
                Prompt = m.QuestionText,
                QuestionType = "MCQ",
                Marks = m.Marks,
                Choices = m.Choices.OrderBy(c => c.ChoiceOrder).Select(c => c.ChoiceText).ToList()
            });
        }
        foreach (var w in writtens)
        {
            list.Add(new QuizQuestionInputViewModel
            {
                QuestionId = w.WrittenQuestionId,
                Order = w.QuestionOrder,
                Prompt = w.QuestionText,
                QuestionType = "Written",
                Marks = w.Marks
            });
        }
        return list.OrderBy(q => q.Order).ToList();
    }
}
