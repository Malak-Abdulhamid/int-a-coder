using LearningPlatform.Data;
using LearningPlatform.Models.Assessments;
using LearningPlatform.Models.Courses;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Student;
using LearningPlatform.ViewModels.Teacher;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class TeacherContentService : ITeacherContentService
{
    private readonly ApplicationDbContext _db;

    public TeacherContentService(ApplicationDbContext db) => _db = db;

    public async Task<LessonEditorViewModel?> GetLessonEditorAsync(string userId, int? lessonId, int moduleId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;

        if (lessonId.HasValue)
        {
            var lesson = await _db.Lessons.AsNoTracking()
                .Include(l => l.Module).ThenInclude(m => m.Course)
                .FirstOrDefaultAsync(l => l.LessonId == lessonId.Value && l.Module.Course.TeacherId == teacher.TeacherId);
            if (lesson is null) return null;

            return new LessonEditorViewModel
            {
                LessonId = lesson.LessonId,
                ModuleId = lesson.ModuleId,
                CourseId = lesson.Module.CourseId,
                CourseName = lesson.Module.Course.Name,
                ModuleName = $"Module {lesson.Module.ModuleOrder} · {lesson.Module.Name}",
                Title = lesson.Title,
                Description = lesson.Description,
                LessonOrder = lesson.LessonOrder,
                VideoUrl = lesson.VideoUrl,
                PreviewYouTubeVideoId = LessonPlayerViewModel.ExtractYouTubeVideoId(lesson.VideoUrl)
            };
        }

        var module = await _db.Modules.AsNoTracking()
            .Include(m => m.Course)
            .Include(m => m.Lessons)
            .FirstOrDefaultAsync(m => m.ModuleId == moduleId && m.Course.TeacherId == teacher.TeacherId);
        if (module is null) return null;

        return new LessonEditorViewModel
        {
            ModuleId = module.ModuleId,
            CourseId = module.CourseId,
            CourseName = module.Course.Name,
            ModuleName = $"Module {module.ModuleOrder} · {module.Name}",
            LessonOrder = module.Lessons.Count + 1
        };
    }

    public async Task<ServiceResult> SaveLessonAsync(string userId, LessonEditorViewModel model)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        var module = await _db.Modules
            .Include(m => m.Course)
            .FirstOrDefaultAsync(m => m.ModuleId == model.ModuleId && m.Course.TeacherId == teacher.TeacherId);
        if (module is null) return new(false, "Module not found or access denied.");

        if (model.LessonId.HasValue)
        {
            var lesson = await _db.Lessons.FirstOrDefaultAsync(l => l.LessonId == model.LessonId.Value && l.ModuleId == module.ModuleId);
            if (lesson is null) return new(false, "Lesson not found.");
            lesson.Title = model.Title.Trim();
            lesson.Description = model.Description?.Trim();
            lesson.LessonOrder = model.LessonOrder;
            lesson.VideoUrl = string.IsNullOrWhiteSpace(model.VideoUrl) ? null : model.VideoUrl.Trim();
            await _db.SaveChangesAsync();
            return new(true, CreatedId: module.CourseId);
        }
        else
        {
            _db.Lessons.Add(new Lesson
            {
                ModuleId = module.ModuleId,
                Title = model.Title.Trim(),
                Description = model.Description?.Trim(),
                LessonOrder = model.LessonOrder,
                VideoUrl = string.IsNullOrWhiteSpace(model.VideoUrl) ? null : model.VideoUrl.Trim()
            });
            await _db.SaveChangesAsync();
            return new(true, CreatedId: module.CourseId);
        }
    }

    public async Task<ServiceResult> DeleteLessonAsync(string userId, int lessonId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        var lesson = await _db.Lessons
            .Include(l => l.Module).ThenInclude(m => m.Course)
            .Include(l => l.QuizLessons)
            .Include(l => l.Assignments)
            .FirstOrDefaultAsync(l => l.LessonId == lessonId && l.Module.Course.TeacherId == teacher.TeacherId);
        if (lesson is null) return new(false, "Lesson not found or access denied.");

        var quizIds = lesson.QuizLessons.Select(q => q.QuizLessonId).ToList();
        var assignmentIds = lesson.Assignments.Select(a => a.AssignmentId).ToList();

        var hasQuizAttempts = quizIds.Count > 0 && await _db.QuizAttempts.AnyAsync(a => a.QuizLessonId != null && quizIds.Contains(a.QuizLessonId.Value));
        var hasSubmissions = assignmentIds.Count > 0 && await _db.AssignmentSubmissions.AnyAsync(s => assignmentIds.Contains(s.AssignmentId));
        if (hasQuizAttempts || hasSubmissions)
            return new(false, "Cannot delete this lesson because students have already submitted quiz attempts or assignments for it.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var progresses = await _db.LessonProgresses.Where(lp => lp.LessonId == lesson.LessonId).ToListAsync();
            _db.LessonProgresses.RemoveRange(progresses);

            if (quizIds.Count > 0)
            {
                var mcqs = await _db.Mcqs.Where(m => m.QuizLessonId != null && quizIds.Contains(m.QuizLessonId.Value)).ToListAsync();
                var writtens = await _db.QuestionWrittens.Where(w => w.QuizLessonId != null && quizIds.Contains(w.QuizLessonId.Value)).ToListAsync();
                _db.Mcqs.RemoveRange(mcqs);
                _db.QuestionWrittens.RemoveRange(writtens);
                _db.QuizLessons.RemoveRange(lesson.QuizLessons);
            }

            if (lesson.Assignments.Count > 0)
                _db.Assignments.RemoveRange(lesson.Assignments);

            var courseId = lesson.Module.CourseId;
            _db.Lessons.Remove(lesson);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, CreatedId: courseId);
        }
        catch
        {
            await tx.RollbackAsync();
            return new(false, "Could not delete lesson right now.");
        }
    }

    public async Task<QuizBuilderViewModel?> GetQuizBuilderAsync(string userId, int? quizId, string quizType, int parentId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;

        var isModule = !string.Equals(quizType, "Lesson", StringComparison.OrdinalIgnoreCase);

        if (isModule)
        {
            var module = await _db.Modules.AsNoTracking()
                .Include(m => m.Course)
                .Include(m => m.QuizModule).ThenInclude(q => q!.Mcqs).ThenInclude(mcq => mcq.Choices)
                .Include(m => m.QuizModule).ThenInclude(q => q!.WrittenQuestions)
                .FirstOrDefaultAsync(m =>
                    (quizId.HasValue && m.QuizModule != null && m.QuizModule.QuizModuleId == quizId.Value || m.ModuleId == parentId) &&
                    m.Course.TeacherId == teacher.TeacherId);

            if (module is null) return null;

            var q = module.QuizModule;
            return new QuizBuilderViewModel
            {
                QuizId = q?.QuizModuleId,
                QuizType = "Module",
                ParentId = module.ModuleId,
                CourseId = module.CourseId,
                Title = q?.Title ?? $"{module.Name} · Mandatory Module Quiz",
                TotalMarks = q?.TotalMarks ?? 10,
                MaxAttempts = q?.MaxAttempts,
                Questions = q is null ? new() : MapQuestions(q.Mcqs, q.WrittenQuestions)
            };
        }
        else
        {
            var lesson = await _db.Lessons.AsNoTracking()
                .Include(l => l.Module).ThenInclude(m => m.Course)
                .Include(l => l.QuizLessons).ThenInclude(q => q.Mcqs).ThenInclude(mcq => mcq.Choices)
                .Include(l => l.QuizLessons).ThenInclude(q => q.WrittenQuestions)
                .FirstOrDefaultAsync(l =>
                    (quizId.HasValue && l.QuizLessons.Any(ql => ql.QuizLessonId == quizId.Value) || l.LessonId == parentId) &&
                    l.Module.Course.TeacherId == teacher.TeacherId);

            if (lesson is null) return null;

            var q = quizId.HasValue ? lesson.QuizLessons.FirstOrDefault(x => x.QuizLessonId == quizId.Value) : lesson.QuizLessons.FirstOrDefault();
            return new QuizBuilderViewModel
            {
                QuizId = q?.QuizLessonId,
                QuizType = "Lesson",
                ParentId = lesson.LessonId,
                CourseId = lesson.Module.CourseId,
                Title = q?.Title ?? $"{lesson.Title} · Practice Quiz",
                TotalMarks = q?.TotalMarks ?? 6,
                MaxAttempts = q?.MaxAttempts,
                Questions = q is null ? new() : MapQuestions(q.Mcqs, q.WrittenQuestions)
            };
        }
    }

    public async Task<ServiceResult> SaveQuizAsync(string userId, QuizBuilderViewModel model)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        if (model.TotalMarks <= 0)
            return new(false, "Quiz total marks must be greater than 0.");

        // Conditional per-question validation (MCQ vs Written) + marks sum check
        var nonEmptyQuestions = model.Questions.Where(q => !string.IsNullOrWhiteSpace(q.Prompt)).ToList();
        decimal allocatedMarks = 0m;
        for (var i = 0; i < nonEmptyQuestions.Count; i++)
        {
            var q = nonEmptyQuestions[i];
            if (q.Marks <= 0)
                return new(false, $"Question {i + 1} marks must be greater than 0.");
            if (q.Marks > model.TotalMarks)
                return new(false, $"Question {i + 1} marks ({q.Marks:0.00}) cannot exceed the quiz total marks ({model.TotalMarks:0.00}).");

            allocatedMarks += q.Marks;

            if (string.Equals(q.QuestionType, "Written", StringComparison.OrdinalIgnoreCase))
            {
                q.Choices.Clear();
            }
            else
            {
                var validChoices = q.Choices.Where(c => !string.IsNullOrWhiteSpace(c.Text)).ToList();
                if (validChoices.Count < 2)
                    return new(false, $"MCQ Question {i + 1} must have at least 2 answer choices.");
                if (!validChoices.Any(c => c.IsCorrect))
                    return new(false, $"MCQ Question {i + 1} must have at least one choice marked as the model answer (Correct).");
            }
        }

        if (nonEmptyQuestions.Count > 0 && allocatedMarks != model.TotalMarks)
            return new(false, $"Sum of question marks ({allocatedMarks:0.00}) must equal the quiz total marks ({model.TotalMarks:0.00}).");

        var isModule = !string.Equals(model.QuizType, "Lesson", StringComparison.OrdinalIgnoreCase);

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            int courseId;
            int? quizModuleId = null;
            int? quizLessonId = null;

            if (isModule)
            {
                var module = await _db.Modules
                    .Include(m => m.Course)
                    .Include(m => m.QuizModule)
                    .FirstOrDefaultAsync(m => m.ModuleId == model.ParentId && m.Course.TeacherId == teacher.TeacherId);
                if (module is null) return new(false, "Module not found or access denied.");

                courseId = module.CourseId;
                var q = module.QuizModule;
                if (q is null)
                {
                    q = new QuizModule
                    {
                        ModuleId = module.ModuleId,
                        Title = model.Title.Trim(),
                        TotalMarks = model.TotalMarks,
                        MaxAttempts = model.MaxAttempts,
                        QuizOrder = 1
                    };
                    _db.QuizModules.Add(q);
                }
                else
                {
                    q.Title = model.Title.Trim();
                    q.TotalMarks = model.TotalMarks;
                    q.MaxAttempts = model.MaxAttempts;
                }
                await _db.SaveChangesAsync();
                quizModuleId = q.QuizModuleId;

                await ReplaceQuizQuestionsAsync(model.Questions, quizModuleId, null);
            }
            else
            {
                var lesson = await _db.Lessons
                    .Include(l => l.Module).ThenInclude(m => m.Course)
                    .FirstOrDefaultAsync(l => l.LessonId == model.ParentId && l.Module.Course.TeacherId == teacher.TeacherId);
                if (lesson is null) return new(false, "Lesson not found or access denied.");

                courseId = lesson.Module.CourseId;
                var q = model.QuizId.HasValue
                    ? await _db.QuizLessons.FirstOrDefaultAsync(x => x.QuizLessonId == model.QuizId.Value && x.LessonId == lesson.LessonId)
                    : null;

                if (q is null)
                {
                    q = new QuizLesson
                    {
                        LessonId = lesson.LessonId,
                        Title = model.Title.Trim(),
                        TotalMarks = model.TotalMarks,
                        MaxAttempts = model.MaxAttempts,
                        QuizOrder = 1
                    };
                    _db.QuizLessons.Add(q);
                }
                else
                {
                    q.Title = model.Title.Trim();
                    q.TotalMarks = model.TotalMarks;
                    q.MaxAttempts = model.MaxAttempts;
                }
                await _db.SaveChangesAsync();
                quizLessonId = q.QuizLessonId;

                await ReplaceQuizQuestionsAsync(model.Questions, null, quizLessonId);
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, CreatedId: courseId);
        }
        catch
        {
            await tx.RollbackAsync();
            return new(false, "Could not save quiz. Verify question prompts and marks.");
        }
    }

    public async Task<AssignmentEditorViewModel?> GetAssignmentEditorAsync(string userId, int? assignmentId, int lessonId)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return null;

        if (assignmentId.HasValue)
        {
            var a = await _db.Assignments.AsNoTracking()
                .Include(x => x.Lesson).ThenInclude(l => l.Module).ThenInclude(m => m.Course)
                .FirstOrDefaultAsync(x => x.AssignmentId == assignmentId.Value && x.Lesson.Module.Course.TeacherId == teacher.TeacherId);
            if (a is null) return null;

            return new AssignmentEditorViewModel
            {
                AssignmentId = a.AssignmentId,
                LessonId = a.LessonId,
                CourseId = a.Lesson.Module.CourseId,
                Title = a.Title,
                Instructions = a.Instructions,
                MaxGrade = a.MaxGrade
            };
        }

        var lesson = await _db.Lessons.AsNoTracking()
            .Include(l => l.Module).ThenInclude(m => m.Course)
            .FirstOrDefaultAsync(l => l.LessonId == lessonId && l.Module.Course.TeacherId == teacher.TeacherId);
        if (lesson is null) return null;

        return new AssignmentEditorViewModel
        {
            LessonId = lesson.LessonId,
            CourseId = lesson.Module.CourseId,
            MaxGrade = 20
        };
    }

    public async Task<ServiceResult> SaveAssignmentAsync(string userId, AssignmentEditorViewModel model)
    {
        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId);
        if (teacher is null) return new(false, "Teacher profile not found.");

        var lesson = await _db.Lessons
            .Include(l => l.Module).ThenInclude(m => m.Course)
            .FirstOrDefaultAsync(l => l.LessonId == model.LessonId && l.Module.Course.TeacherId == teacher.TeacherId);
        if (lesson is null) return new(false, "Lesson not found or access denied.");

        if (model.AssignmentId.HasValue)
        {
            var a = await _db.Assignments.FirstOrDefaultAsync(x => x.AssignmentId == model.AssignmentId.Value && x.LessonId == lesson.LessonId);
            if (a is null) return new(false, "Assignment not found.");
            a.Title = model.Title.Trim();
            a.Instructions = model.Instructions?.Trim();
            a.MaxGrade = model.MaxGrade;
        }
        else
        {
            _db.Assignments.Add(new Assignment
            {
                LessonId = lesson.LessonId,
                Title = model.Title.Trim(),
                Instructions = model.Instructions?.Trim(),
                MaxGrade = model.MaxGrade,
                CreatedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();
        return new(true, CreatedId: lesson.Module.CourseId);
    }

    private async Task ReplaceQuizQuestionsAsync(List<QuizBuilderQuestionViewModel> questions, int? quizModuleId, int? quizLessonId)
    {
        var oldMcqs = quizModuleId.HasValue
            ? await _db.Mcqs.Include(m => m.Choices).Where(m => m.QuizModuleId == quizModuleId).ToListAsync()
            : await _db.Mcqs.Include(m => m.Choices).Where(m => m.QuizLessonId == quizLessonId).ToListAsync();

        var oldWrittens = quizModuleId.HasValue
            ? await _db.QuestionWrittens.Where(w => w.QuizModuleId == quizModuleId).ToListAsync()
            : await _db.QuestionWrittens.Where(w => w.QuizLessonId == quizLessonId).ToListAsync();

        var oldMcqIds = oldMcqs.Select(m => m.McqId).ToList();
        var oldChoiceIds = oldMcqs.SelectMany(m => m.Choices).Select(c => c.ChoiceId).ToList();
        var oldWrittenIds = oldWrittens.Select(w => w.WrittenQuestionId).ToList();

        if (oldMcqIds.Count > 0 || oldChoiceIds.Count > 0 || oldWrittenIds.Count > 0)
        {
            var affectedAnswers = await _db.QuizAttemptAnswers
                .Where(a =>
                    (a.McqId != null && oldMcqIds.Contains(a.McqId.Value)) ||
                    (a.SelectedChoiceId != null && oldChoiceIds.Contains(a.SelectedChoiceId.Value)) ||
                    (a.WrittenQuestionId != null && oldWrittenIds.Contains(a.WrittenQuestionId.Value)))
                .ToListAsync();

            foreach (var ans in affectedAnswers)
            {
                if (ans.McqId.HasValue && oldMcqIds.Contains(ans.McqId.Value)) ans.McqId = null;
                if (ans.SelectedChoiceId.HasValue && oldChoiceIds.Contains(ans.SelectedChoiceId.Value)) ans.SelectedChoiceId = null;
                if (ans.WrittenQuestionId.HasValue && oldWrittenIds.Contains(ans.WrittenQuestionId.Value)) ans.WrittenQuestionId = null;
            }
            if (affectedAnswers.Count > 0)
                await _db.SaveChangesAsync();
        }

        var oldChoices = oldMcqs.SelectMany(m => m.Choices).ToList();
        if (oldChoices.Count > 0) _db.Choices.RemoveRange(oldChoices);
        if (oldMcqs.Count > 0) _db.Mcqs.RemoveRange(oldMcqs);
        if (oldWrittens.Count > 0) _db.QuestionWrittens.RemoveRange(oldWrittens);
        await _db.SaveChangesAsync();

        await AddQuestionsAsync(questions, quizModuleId, quizLessonId);
    }

    private async Task AddQuestionsAsync(List<QuizBuilderQuestionViewModel> questions, int? quizModuleId, int? quizLessonId)
    {
        int order = 1;
        foreach (var q in questions.Where(x => !string.IsNullOrWhiteSpace(x.Prompt)))
        {
            var marks = q.Marks > 0 ? q.Marks : 1;
            if (q.QuestionType == "MCQ")
            {
                var mcq = new Mcq
                {
                    QuestionText = q.Prompt.Trim(),
                    Marks = marks,
                    QuestionOrder = order++,
                    QuizModuleId = quizModuleId,
                    QuizLessonId = quizLessonId
                };
                _db.Mcqs.Add(mcq);
                await _db.SaveChangesAsync();

                int cOrder = 1;
                foreach (var c in q.Choices.Where(ch => !string.IsNullOrWhiteSpace(ch.Text)))
                {
                    _db.Choices.Add(new Choice
                    {
                        McqId = mcq.McqId,
                        ChoiceText = c.Text.Trim(),
                        ChoiceOrder = cOrder++,
                        IsCorrect = c.IsCorrect
                    });
                }
            }
            else
            {
                _db.QuestionWrittens.Add(new QuestionWritten
                {
                    QuestionText = q.Prompt.Trim(),
                    Marks = marks,
                    QuestionOrder = order++,
                    Status = "Active",
                    QuizModuleId = quizModuleId,
                    QuizLessonId = quizLessonId
                });
            }
        }
    }

    private static List<QuizBuilderQuestionViewModel> MapQuestions(ICollection<Mcq> mcqs, ICollection<QuestionWritten> writtens)
    {
        var list = new List<(int Order, QuizBuilderQuestionViewModel Q)>();
        foreach (var m in mcqs)
        {
            list.Add((m.QuestionOrder, new QuizBuilderQuestionViewModel
            {
                QuestionId = m.McqId,
                Prompt = m.QuestionText,
                QuestionType = "MCQ",
                Marks = m.Marks,
                Choices = m.Choices.OrderBy(c => c.ChoiceOrder).Select(c => new QuizBuilderChoiceViewModel
                {
                    Text = c.ChoiceText,
                    IsCorrect = c.IsCorrect
                }).ToList()
            }));
        }
        foreach (var w in writtens)
        {
            list.Add((w.QuestionOrder, new QuizBuilderQuestionViewModel
            {
                QuestionId = w.WrittenQuestionId,
                Prompt = w.QuestionText,
                QuestionType = "Written",
                Marks = w.Marks
            }));
        }
        return list.OrderBy(x => x.Order).Select(x => x.Q).ToList();
    }
}
