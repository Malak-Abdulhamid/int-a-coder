using LearningPlatform.Models.Courses;
using LearningPlatform.Models.Progress;

namespace LearningPlatform.Models.Assessments;

public class QuizModule
{
    public int QuizModuleId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal TotalMarks { get; set; }
    public int QuizOrder { get; set; } = 1;
    public int? MaxAttempts { get; set; }
    public int ModuleId { get; set; }

    public Module Module { get; set; } = null!;
    public ICollection<Mcq> Mcqs { get; set; } = new List<Mcq>();
    public ICollection<QuestionWritten> WrittenQuestions { get; set; } = new List<QuestionWritten>();
    public ICollection<QuizAttempt> QuizAttempts { get; set; } = new List<QuizAttempt>();
}

public class QuizLesson
{
    public int QuizLessonId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal TotalMarks { get; set; }
    public int QuizOrder { get; set; } = 1;
    public string? Description { get; set; }
    public int? MaxAttempts { get; set; }
    public int LessonId { get; set; }

    public Lesson Lesson { get; set; } = null!;
    public ICollection<Mcq> Mcqs { get; set; } = new List<Mcq>();
    public ICollection<QuestionWritten> WrittenQuestions { get; set; } = new List<QuestionWritten>();
    public ICollection<QuizAttempt> QuizAttempts { get; set; } = new List<QuizAttempt>();
}

public class Assignment
{
    public int AssignmentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Instructions { get; set; }
    public decimal MaxGrade { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int LessonId { get; set; }

    public Lesson Lesson { get; set; } = null!;
    public ICollection<AssignmentSubmission> Submissions { get; set; } = new List<AssignmentSubmission>();
}

public class Mcq
{
    public int McqId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public decimal Marks { get; set; }
    public int QuestionOrder { get; set; }
    public int? QuizModuleId { get; set; }
    public int? QuizLessonId { get; set; }

    public QuizModule? QuizModule { get; set; }
    public QuizLesson? QuizLesson { get; set; }
    public ICollection<Choice> Choices { get; set; } = new List<Choice>();
    public ICollection<QuizAttemptAnswer> AttemptAnswers { get; set; } = new List<QuizAttemptAnswer>();
}

public class Choice
{
    public int ChoiceId { get; set; }
    public string ChoiceText { get; set; } = string.Empty;
    public int ChoiceOrder { get; set; }
    public bool IsCorrect { get; set; }
    public int McqId { get; set; }

    public Mcq Mcq { get; set; } = null!;
    public ICollection<QuizAttemptAnswer> SelectedInAnswers { get; set; } = new List<QuizAttemptAnswer>();
}

public class QuestionWritten
{
    public int WrittenQuestionId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public decimal Marks { get; set; }
    public int QuestionOrder { get; set; }
    public string Status { get; set; } = "Active";
    public int? QuizModuleId { get; set; }
    public int? QuizLessonId { get; set; }

    public QuizModule? QuizModule { get; set; }
    public QuizLesson? QuizLesson { get; set; }
    public ICollection<QuizAttemptAnswer> AttemptAnswers { get; set; } = new List<QuizAttemptAnswer>();
}
